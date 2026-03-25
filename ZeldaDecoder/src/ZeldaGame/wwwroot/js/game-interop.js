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
    }
};
