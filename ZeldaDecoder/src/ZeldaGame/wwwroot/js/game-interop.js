// Game interop module for Blazor WASM <-> Canvas communication.
// Exported as "gameInterop" module object for [JSImport] binding.

let canvas = null;
let ctx = null;
let imageData = null;
let dotnetExports = null;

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
