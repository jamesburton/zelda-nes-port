// Game interop module for Blazor WASM <-> Canvas communication.
// Exported as "gameInterop" module object for [JSImport] binding.

let canvas = null;
let ctx = null;
let imageData = null;
let dotnetExports = null;

// --- Audio state ---
let audioCtx = null;
let audioChannels = []; // {osc, gain, type, currentDuty}
let masterVolume = 0.5;
let isMuted = false;
let channelVolumes = [0, 0, 0, 0]; // Track per-channel volumes for mute/unmute restore
let noiseBuffer = null;
let noiseSource = null;
let noiseGain = null;

// Pre-built PeriodicWave objects for NES pulse duty cycles (12.5%, 25%, 50%, 75%)
let dutyWaves = [];

/**
 * Generate Fourier coefficients for a pulse wave with given duty cycle.
 * NES APU uses 4 duty cycles: 12.5%, 25%, 50%, 75%.
 * @param {number} duty - Duty cycle as fraction (0.125, 0.25, 0.5, 0.75)
 * @param {number} numHarmonics - Number of harmonics
 * @returns {{real: Float32Array, imag: Float32Array}}
 */
function generatePulseCoefficients(duty, numHarmonics) {
    const real = new Float32Array(numHarmonics + 1);
    const imag = new Float32Array(numHarmonics + 1);
    real[0] = 0;
    imag[0] = 0;
    for (let n = 1; n <= numHarmonics; n++) {
        // Fourier series for pulse wave: b_n = (2/(n*pi)) * sin(n*pi*duty)
        imag[n] = (2 / (n * Math.PI)) * Math.sin(n * Math.PI * duty);
        real[n] = 0;
    }
    return { real, imag };
}

/**
 * Generate LFSR noise buffer matching NES noise channel characteristics.
 * @param {AudioContext} ctx - Audio context for sample rate
 * @returns {AudioBuffer} 2-second looping noise buffer
 */
function generateNoiseBuffer(ctx) {
    const sampleRate = ctx.sampleRate;
    const length = sampleRate * 2; // 2 seconds
    const buffer = ctx.createBuffer(1, length, sampleRate);
    const data = buffer.getChannelData(0);

    // NES LFSR-style noise generation
    let lfsr = 1;
    for (let i = 0; i < length; i++) {
        // Feedback bit from bits 0 and 1 (short mode approximation)
        const feedback = ((lfsr >> 0) ^ (lfsr >> 1)) & 1;
        lfsr = (lfsr >> 1) | (feedback << 14);
        data[i] = (lfsr & 1) ? 0.5 : -0.5;
    }
    return buffer;
}

export const gameInterop = {
    /**
     * Initialize the canvas context and ImageData buffer.
     * @param {number} width - Canvas width (256)
     * @param {number} height - Canvas height (240)
     */
    initCanvas(width, height) {
        canvas = document.getElementById("game-canvas");
        if (!canvas) {
            console.error("game-interop: canvas element not found");
            return;
        }
        canvas.width = width;
        canvas.height = height;
        ctx = canvas.getContext("2d");
        imageData = ctx.createImageData(width, height);
    },

    /**
     * Render a frame by copying pixel data from .NET MemoryView to canvas.
     * @param {ArrayBufferView} pixelDataView - RGBA pixel data from .NET (MemoryView)
     */
    renderFrame(pixelDataView) {
        if (!ctx || !imageData) return;

        // Copy from MemoryView into ImageData
        const src = new Uint8ClampedArray(pixelDataView.slice());
        imageData.data.set(src);
        ctx.putImageData(imageData, 0, 0);
    },

    /**
     * Load a PNG sprite sheet and extract raw RGBA pixel data.
     * Uses browser-native Image decode for fast PNG loading.
     * @param {string} url - URL of the PNG sprite sheet
     * @returns {Promise<{width: number, height: number, pixels: Uint8Array}>}
     */
    async loadSpriteSheet(url) {
        return new Promise((resolve, reject) => {
            const img = new Image();
            img.onload = () => {
                const offscreen = document.createElement("canvas");
                offscreen.width = img.width;
                offscreen.height = img.height;
                const offCtx = offscreen.getContext("2d");
                offCtx.drawImage(img, 0, 0);
                const imageData = offCtx.getImageData(0, 0, img.width, img.height);
                resolve({
                    width: img.width,
                    height: img.height,
                    pixels: new Uint8Array(imageData.data.buffer)
                });
            };
            img.onerror = () => reject(new Error(`Failed to load sprite sheet: ${url}`));
            img.src = url;
        });
    },

    /**
     * Extract 2bpp color indices from RGBA sprite sheet pixels.
     * Maps each pixel to a color index (0-3) by comparing against palette colors.
     * For sprite sheets rendered with palette 0, this reverses the palette mapping.
     * @param {Uint8Array} rgbaPixels - Raw RGBA pixels from loadSpriteSheet
     * @param {number} width - Image width
     * @param {number} height - Image height
     * @returns {Uint8Array} Color indices (one byte per pixel, values 0-3)
     */
    extractColorIndices(rgbaPixels, width, height) {
        const indices = new Uint8Array(width * height);
        for (let i = 0; i < width * height; i++) {
            const r = rgbaPixels[i * 4];
            const g = rgbaPixels[i * 4 + 1];
            const b = rgbaPixels[i * 4 + 2];
            const a = rgbaPixels[i * 4 + 3];

            // Transparent pixels are color index 0
            if (a < 128) {
                indices[i] = 0;
            } else if (r === 0 && g === 0 && b === 0) {
                // Black = could be color index 0 or actual black palette color
                indices[i] = 0;
            } else {
                // Non-transparent, non-black: assign indices 1-3 based on brightness
                const brightness = (r + g + b) / 3;
                if (brightness < 85) indices[i] = 1;
                else if (brightness < 170) indices[i] = 2;
                else indices[i] = 3;
            }
        }
        return indices;
    },

    /**
     * Start the requestAnimationFrame game loop.
     * Calls back into .NET via JSExport on each frame.
     */
    async startGameLoop() {
        // Get .NET exports for calling Tick, OnKeyDown, OnKeyUp
        const runtime = globalThis.getDotnetRuntime(0);
        const exports = await runtime.getAssemblyExports("ZeldaGame.dll");
        dotnetExports = exports.ZeldaGame.Engine.JsInterop;

        // Expose ROM loader globally so index.html buttons/drag-drop can call it
        window._dotnetRomLoader = (base64) => dotnetExports.OnRomLoaded(base64);

        // Input listeners
        document.addEventListener("keydown", (e) => {
            e.preventDefault();
            dotnetExports.OnKeyDown(e.keyCode);
        });

        document.addEventListener("keyup", (e) => {
            e.preventDefault();
            dotnetExports.OnKeyUp(e.keyCode);
        });

        // Game loop
        function frame(timestamp) {
            dotnetExports.Tick(timestamp);
            requestAnimationFrame(frame);
        }
        requestAnimationFrame(frame);
    },

    // --- Audio methods ---

    /**
     * Initialize Web Audio API context and NES APU channel nodes.
     * Creates 2 pulse oscillators, 1 triangle oscillator, 1 noise buffer source.
     */
    initAudio() {
        if (audioCtx) return; // Already initialized

        audioCtx = new AudioContext();

        // Pre-build PeriodicWave objects for NES duty cycles
        const duties = [0.125, 0.25, 0.5, 0.75];
        dutyWaves = duties.map(d => {
            const coeffs = generatePulseCoefficients(d, 64);
            return audioCtx.createPeriodicWave(coeffs.real, coeffs.imag, { disableNormalization: false });
        });

        // Channel 0: Pulse1
        // Channel 1: Pulse2
        for (let i = 0; i < 2; i++) {
            const osc = audioCtx.createOscillator();
            const gain = audioCtx.createGain();
            osc.setPeriodicWave(dutyWaves[2]); // Default 50% duty
            osc.connect(gain);
            gain.connect(audioCtx.destination);
            gain.gain.value = 0;
            osc.start();
            audioChannels.push({ osc, gain, type: "pulse", currentDuty: 2 });
        }

        // Channel 2: Triangle
        {
            const osc = audioCtx.createOscillator();
            const gain = audioCtx.createGain();
            osc.type = "triangle";
            osc.connect(gain);
            gain.connect(audioCtx.destination);
            gain.gain.value = 0;
            osc.start();
            audioChannels.push({ osc, gain, type: "triangle", currentDuty: -1 });
        }

        // Channel 3: Noise (AudioBufferSourceNode with LFSR buffer)
        {
            noiseBuffer = generateNoiseBuffer(audioCtx);
            noiseSource = audioCtx.createBufferSource();
            noiseSource.buffer = noiseBuffer;
            noiseSource.loop = true;
            noiseGain = audioCtx.createGain();
            noiseSource.connect(noiseGain);
            noiseGain.connect(audioCtx.destination);
            noiseGain.gain.value = 0;
            noiseSource.start();
            audioChannels.push({ osc: noiseSource, gain: noiseGain, type: "noise", currentDuty: -1 });
        }

        // Handle AudioContext autoplay policy: resume on first user gesture
        const resumeAudio = () => {
            if (audioCtx && audioCtx.state === "suspended") {
                audioCtx.resume();
            }
        };
        document.addEventListener("keydown", resumeAudio, { once: false });
        document.addEventListener("click", resumeAudio, { once: false });
    },

    /**
     * Set a channel's frequency, volume, and duty cycle.
     * Uses setTargetAtTime for smooth transitions (avoids clicks).
     * @param {number} ch - Channel index (0-3)
     * @param {number} freq - Frequency in Hz (0 = silence)
     * @param {number} vol - Volume 0.0-1.0
     * @param {number} duty - Duty cycle index 0-3 (pulse channels only)
     */
    setChannel(ch, freq, vol, duty) {
        if (!audioCtx || ch < 0 || ch >= audioChannels.length) return;

        const channel = audioChannels[ch];
        const now = audioCtx.currentTime;
        const smoothing = 0.003; // 3ms ramp to avoid clicks

        // Store volume for mute/unmute restore
        channelVolumes[ch] = vol;

        const effectiveVol = isMuted ? 0 : vol * masterVolume;

        if (channel.type === "pulse") {
            // Update frequency
            if (freq > 0) {
                channel.osc.frequency.setTargetAtTime(freq, now, smoothing);
            }
            // Update duty cycle if changed
            if (duty !== channel.currentDuty && duty >= 0 && duty < dutyWaves.length) {
                channel.osc.setPeriodicWave(dutyWaves[duty]);
                channel.currentDuty = duty;
            }
            // Update volume
            channel.gain.gain.setTargetAtTime(effectiveVol, now, smoothing);
        } else if (channel.type === "triangle") {
            if (freq > 0) {
                channel.osc.frequency.setTargetAtTime(freq, now, smoothing);
            }
            channel.gain.gain.setTargetAtTime(effectiveVol, now, smoothing);
        } else if (channel.type === "noise") {
            // Noise channel: volume only (frequency affects playback rate somewhat)
            channel.gain.gain.setTargetAtTime(effectiveVol, now, smoothing);
            if (freq > 0 && channel.osc.playbackRate) {
                // Adjust playback rate for pitch variation
                const rate = Math.max(0.1, Math.min(4.0, freq / 440));
                channel.osc.playbackRate.setTargetAtTime(rate, now, smoothing);
            }
        }
    },

    /**
     * Set the master volume for all audio channels.
     * @param {number} vol - Master volume 0.0-1.0
     */
    setMasterVolume(vol) {
        masterVolume = Math.max(0, Math.min(1, vol));
        if (!audioCtx || isMuted) return;

        const now = audioCtx.currentTime;
        for (let i = 0; i < audioChannels.length; i++) {
            audioChannels[i].gain.gain.setTargetAtTime(
                channelVolumes[i] * masterVolume, now, 0.003
            );
        }
    },

    /**
     * Mute or unmute all audio output.
     * @param {boolean} muted - True to mute, false to unmute
     */
    setMuted(muted) {
        isMuted = muted;
        if (!audioCtx) return;

        const now = audioCtx.currentTime;
        for (let i = 0; i < audioChannels.length; i++) {
            const vol = muted ? 0 : channelVolumes[i] * masterVolume;
            audioChannels[i].gain.gain.setTargetAtTime(vol, now, 0.003);
        }
    },

    /**
     * Load a sprite sheet PNG, extract 2bpp color indices, return as base64 string.
     * (JSImport async cannot return arrays, so we encode as base64.)
     * @param {string} url - URL of the PNG sprite sheet
     * @returns {Promise<string>} Base64-encoded color indices (one byte per pixel, values 0-3)
     */
    async loadSpriteIndices(url) {
        const { width, height, pixels } = await this.loadSpriteSheet(url);
        const indices = this.extractColorIndices(new Uint8Array(pixels), width, height);
        // Convert Uint8Array to base64 string for JSImport marshalling
        let binary = '';
        for (let i = 0; i < indices.length; i++) {
            binary += String.fromCharCode(indices[i]);
        }
        return btoa(binary);
    },

    // --- ROM file upload ---

    /**
     * Set up a ROM file input element and return file bytes as base64 when selected.
     * Creates a hidden file input, triggers it, and resolves with the file contents.
     * @returns {Promise<string>} Base64-encoded ROM file bytes, or empty string if cancelled
     */
    async pickRomFile() {
        return new Promise((resolve) => {
            const input = document.createElement("input");
            input.type = "file";
            input.accept = ".nes";
            input.style.display = "none";
            document.body.appendChild(input);

            input.addEventListener("change", async () => {
                if (input.files && input.files.length > 0) {
                    const file = input.files[0];
                    const buffer = await file.arrayBuffer();
                    const bytes = new Uint8Array(buffer);
                    let binary = '';
                    for (let i = 0; i < bytes.length; i++) {
                        binary += String.fromCharCode(bytes[i]);
                    }
                    resolve(btoa(binary));
                } else {
                    resolve('');
                }
                document.body.removeChild(input);
            });

            input.addEventListener("cancel", () => {
                resolve('');
                document.body.removeChild(input);
            });

            input.click();
        });
    },

    /**
     * Set up drag-and-drop ROM loading on the canvas element.
     * Calls the provided .NET callback with base64-encoded ROM bytes.
     */
    initRomDropZone() {
        const target = document.getElementById("game-canvas") || document.body;

        target.addEventListener("dragover", (e) => {
            e.preventDefault();
            e.dataTransfer.dropEffect = "copy";
        });

        target.addEventListener("drop", async (e) => {
            e.preventDefault();
            const files = e.dataTransfer.files;
            if (files.length > 0 && files[0].name.endsWith(".nes")) {
                const buffer = await files[0].arrayBuffer();
                const bytes = new Uint8Array(buffer);
                let binary = '';
                for (let i = 0; i < bytes.length; i++) {
                    binary += String.fromCharCode(bytes[i]);
                }
                const base64 = btoa(binary);
                if (dotnetExports && dotnetExports.OnRomLoaded) {
                    dotnetExports.OnRomLoaded(base64);
                }
            }
        });
    },

    // --- localStorage save/load methods ---

    /**
     * Load save data JSON from localStorage for the given slot.
     * @param {number} slot - Save slot number (1-3)
     * @returns {string|null} JSON string or null if empty
     */
    loadSave(slot) {
        return localStorage.getItem(`zelda_save_${slot}`);
    },

    /**
     * Write save data JSON to localStorage for the given slot.
     * @param {number} slot - Save slot number (1-3)
     * @param {string} json - Serialized save data
     */
    writeSave(slot, json) {
        localStorage.setItem(`zelda_save_${slot}`, json);
    },

    /**
     * Delete save data from localStorage for the given slot.
     * @param {number} slot - Save slot number (1-3)
     */
    deleteSave(slot) {
        localStorage.removeItem(`zelda_save_${slot}`);
    }
};
