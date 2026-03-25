# Technology Stack

**Project:** Zelda NES Port (ROM Decoder + Blazor Game Engine)
**Researched:** 2026-03-25

## Recommended Stack

### Runtime & Framework

| Technology | Version | Purpose | Why | Confidence |
|------------|---------|---------|-----|------------|
| .NET 10 | 10.0 (LTS) | Runtime for both CLI decoder and Blazor game | LTS release (supported to Nov 2028), improved JS interop, better AOT, framework asset preloading. .NET 9 STS expires Nov 2026 -- no reason to start on it. | HIGH |
| Blazor WebAssembly | .NET 10 Standalone | Browser-based game rendering | Standalone WASM template for offline-capable game. .NET 10 adds 76% smaller blazor.web.js, hot reload for WASM debug, improved byte array interop transfers. | HIGH |
| C# 14 | Latest with .NET 10 | Language | Comes with .NET 10. Source generators, pattern matching, and AOT-friendly constructs matter for both decoder and game. | HIGH |

### ROM Decoder (CLI Tool)

| Technology | Version | Purpose | Why | Confidence |
|------------|---------|---------|-----|------------|
| `System.IO.BinaryReader` + `Span<byte>` | Built-in | Binary ROM parsing | Zero-dependency ROM parsing. BinaryReader for sequential reads, Span<byte>/ReadOnlySpan<byte> for zero-copy slicing of banks. BinaryPrimitives for endian-aware reads. No third-party library needed -- iNES header is 16 bytes and the format is well-documented. | HIGH |
| `System.Text.Json` (source-generated) | Built-in | JSON output for extracted data | AOT-compatible via JsonSerializerContext source generators. Extracted map data, enemy tables, item tables all serialize to JSON for consumption by game engine and future platform targets. | HIGH |
| `SixLabors.ImageSharp` | 3.1.x | PNG export of extracted tiles/sprites | Pure C# image library, no native dependencies. Generates PNG sprite sheets and tile atlases from decoded CHR data. Only dependency the decoder needs. | HIGH |

**Why NOT use NesContainers (ClusterM)?** It parses iNES headers and provides PRG/CHR byte arrays, but Zelda's ROM is straightforward (16-byte header, 8x16KB PRG banks, no CHR ROM). Writing a custom parser is ~50 lines of code and gives full control over bank-switching logic and MMC1-specific data extraction. The library adds dependency for trivial gain.

### Blazor Game Engine (Rendering)

| Technology | Version | Purpose | Why | Confidence |
|------------|---------|---------|-----|------------|
| Custom JS interop (canvas 2D) | N/A | Frame rendering | Write a thin JS module (~100 lines) that owns the canvas, receives a pixel buffer from C# via `putImageData`, and drives the game loop via `requestAnimationFrame`. This avoids the overhead of per-draw-call interop that kills Blazor canvas libraries. PacManBlazor (Steve Dunn) proves this pattern works at 60fps. | HIGH |
| `IJSRuntime` / `[JSImport]` | Built-in | C#-to-JS bridge | .NET 10 `[JSImport]`/`[JSExport]` attributes for direct WASM-to-JS calls without marshalling overhead. One interop call per frame (push pixel buffer), not per shape. | MEDIUM |
| AOT compilation | Built-in | Performance | Ahead-of-Time compilation eliminates JIT warmup and improves frame-consistent performance. Critical for hitting 60fps game loop target. Adds to build time but essential for game workload. | HIGH |

**Why NOT use Blazor.Extensions.Canvas?** Last updated Feb 2021 (v1.1.1), targets Blazor 3.1.5. Each canvas API call is a separate JS interop call. NES renders 256x240 pixels -- drawing shapes individually through interop is unacceptably slow. The pixel-buffer-push pattern is the only viable approach.

**Why NOT use Excubo.Blazor.Canvas?** Better than Blazor.Extensions.Canvas (batching, no JS files), but still wraps individual canvas operations. For a game rendering 60fps, you need to own the rendering pipeline: compute pixel buffer in C#, push entire frame in one interop call.

**Why NOT use SkiaSharp.Views.Blazor?** Adds ~8MB (brotli compressed) to download size for the native Skia WASM module. Overkill for NES-resolution rendering (256x240). The pixel buffer approach is lighter, faster to load, and sufficient for the 2D tile-based rendering this project needs.

### Audio

| Technology | Version | Purpose | Why | Confidence |
|------------|---------|---------|-----|------------|
| `KristofferStrube/Blazor.WebAudio` | Latest | Web Audio API wrapper | C# wrapper around browser Web Audio API. Featured on Microsoft's "On .NET Live". Supports OscillatorNode (pulse/triangle waves), AudioBufferSourceNode (noise channel), GainNode (volume envelopes) -- all needed for NES APU emulation. | MEDIUM |
| Custom JS AudioWorklet | N/A | NES APU synthesis (fallback) | If Blazor.WebAudio interop latency is too high for real-time synthesis, a custom AudioWorklet in JS generates NES square/triangle/noise/DPCM channels directly. C# sends note/frequency commands, JS handles sample-rate audio generation. | MEDIUM |

**Why NOT NAudio?** Desktop-oriented library. Does not run in browser/WebAssembly. Web Audio API is the only viable audio path in browser context.

### Testing

| Technology | Version | Purpose | Why | Confidence |
|------------|---------|---------|-----|------------|
| xUnit | 2.x | Unit testing | .NET standard. Test ROM decoder output against known-good values from Computer Archaeology and Data Crystal references. | HIGH |
| bUnit | Latest | Blazor component testing | Blazor-specific test framework for component rendering. Test game UI components. | MEDIUM |
| Verify (VerifyTests) | Latest | Snapshot testing | Snapshot-test decoded tile PNGs and JSON outputs against golden files. Ensures decoder accuracy across changes. | MEDIUM |

### Build & Tooling

| Technology | Version | Purpose | Why | Confidence |
|------------|---------|---------|-----|------------|
| .NET CLI (`dotnet`) | 10.0 | Build, test, publish | Standard .NET toolchain. `dotnet publish` with WASM AOT for game deployment. | HIGH |
| `wasm-tools` workload | .NET 10 | WASM AOT compilation | Required for Blazor WebAssembly AOT. `dotnet workload install wasm-tools`. | HIGH |

## Project Structure

```
zelda-nes-port/
  src/
    ZeldaDecoder/              # .NET 10 Console App (CLI tool)
      Program.cs               # CLI entry point
      Rom/                     # iNES parsing, bank extraction
      Tiles/                   # CHR-RAM tile decoding, palette application
      Maps/                    # Overworld/dungeon map extraction
      Enemies/                 # Enemy data tables
      Items/                   # Item/shop data
      Audio/                   # Music/SFX data extraction
      Output/                  # JSON + PNG serialization
    ZeldaDecoder.Core/         # .NET 10 Class Library (shared types)
      Models/                  # Data models (Tile, Map, Enemy, Item, etc.)
    ZeldaGame/                 # Blazor WebAssembly Standalone App
      wwwroot/
        js/
          renderer.js          # Canvas pixel buffer rendering
          audio.js             # Web Audio API / AudioWorklet
        data/                  # Decoded game data (JSON + PNGs)
      Engine/                  # Game loop, state machine, physics
      Rendering/               # Pixel buffer generation, sprite compositing
      Audio/                   # Audio playback coordination
      Input/                   # Keyboard input handling
  tests/
    ZeldaDecoder.Tests/        # xUnit tests for decoder
    ZeldaGame.Tests/           # bUnit tests for game
```

## Alternatives Considered

| Category | Recommended | Alternative | Why Not |
|----------|-------------|-------------|---------|
| ROM Parsing | Custom BinaryReader/Span | NesContainers NuGet | Zelda ROM is simple (16-byte header + 8 banks). Library adds dependency for ~50 lines of work. |
| Canvas Rendering | Custom JS pixel buffer | Blazor.Extensions.Canvas | Unmaintained (2021), per-call interop kills 60fps performance. |
| Canvas Rendering | Custom JS pixel buffer | SkiaSharp.Views.Blazor | 8MB+ download overhead for 256x240 pixel rendering. Massive overkill. |
| Canvas Rendering | Custom JS pixel buffer | Excubo.Blazor.Canvas | Still wraps individual canvas ops. Game needs one-call-per-frame pattern. |
| Image Export | SixLabors.ImageSharp | System.Drawing | System.Drawing requires native GDI+ on Windows, not cross-platform. ImageSharp is pure C#. |
| Audio | Blazor.WebAudio + custom JS | NAudio | NAudio is desktop-only, cannot run in browser WebAssembly. |
| .NET Version | .NET 10 (LTS) | .NET 9 (STS) | .NET 9 EOL Nov 2026. Starting a new project on a dying runtime makes no sense. |
| JSON | System.Text.Json (source-gen) | Newtonsoft.Json | Built-in, AOT-compatible, no dependency. Newtonsoft adds bloat and isn't AOT-friendly. |

## Installation

```bash
# Install .NET 10 SDK (if not already installed)
# Download from https://dotnet.microsoft.com/download/dotnet/10.0

# Install WASM build tools
dotnet workload install wasm-tools

# Create solution
dotnet new sln -n ZeldaNesPort

# Create projects
dotnet new console -n ZeldaDecoder -f net10.0
dotnet new classlib -n ZeldaDecoder.Core -f net10.0
dotnet new blazorwasm -n ZeldaGame -f net10.0 --empty
dotnet new xunit -n ZeldaDecoder.Tests -f net10.0
dotnet new xunit -n ZeldaGame.Tests -f net10.0

# Add to solution
dotnet sln add src/ZeldaDecoder src/ZeldaDecoder.Core src/ZeldaGame tests/ZeldaDecoder.Tests tests/ZeldaGame.Tests

# Add packages
cd src/ZeldaDecoder
dotnet add package SixLabors.ImageSharp

cd ../ZeldaGame
dotnet add package KristofferStrube.Blazor.WebAudio

cd ../../tests/ZeldaDecoder.Tests
dotnet add package Verify.Xunit

cd ../ZeldaGame.Tests
dotnet add package bunit
```

## Key Technical Decisions

### Pixel Buffer Pattern (Critical)

The single most important architectural decision for the game engine. Instead of calling canvas draw methods from C# (which crosses the interop boundary per call), the engine:

1. Maintains a `byte[]` frame buffer (256 x 240 x 4 = 245,760 bytes RGBA) in C#
2. Composites all tiles, sprites, and effects into this buffer each frame
3. Pushes the entire buffer to JS in ONE interop call per frame
4. JS creates an `ImageData` from the buffer and calls `putImageData`

This pattern is proven by PacManBlazor and aligns with .NET 10's improved byte array transfer performance.

### NES Resolution and Scaling

- Native NES: 256x240 pixels
- Canvas renders at native resolution
- CSS `image-rendering: pixelated` + CSS transform for scaling to viewport
- No anti-aliasing, no interpolation -- pixel-perfect upscaling

### AOT Compilation

Enable in the game project's `.csproj`:
```xml
<PropertyGroup>
  <RunAOTCompilation>true</RunAOTCompilation>
</PropertyGroup>
```

Increases build time significantly (~2-5 minutes) but eliminates JIT warmup and provides consistent frame timing.

## Sources

- [.NET 10 Announcement](https://devblogs.microsoft.com/dotnet/announcing-dotnet-10/) - HIGH confidence
- [Blazor .NET 10 Changes](https://www.telerik.com/blogs/net-10-has-arrived-heres-whats-changed-blazor) - HIGH confidence
- [PacManBlazor (Steve Dunn)](https://github.com/SteveDunn/PacManBlazor) - HIGH confidence, proven game-in-Blazor architecture
- [Computer Archaeology - Zelda](https://www.computerarcheology.com/NES/Zelda/) - HIGH confidence, definitive ROM structure reference
- [Data Crystal - Zelda ROM Map](https://datacrystal.tcrf.net/wiki/The_Legend_of_Zelda/ROM_map) - HIGH confidence, detailed offset tables
- [NESdev Wiki - MMC1](https://www.nesdev.org/wiki/MMC1) - HIGH confidence, mapper documentation
- [NESdev Wiki - iNES](https://www.nesdev.org/wiki/INES) - HIGH confidence, ROM format specification
- [SixLabors.ImageSharp NuGet](https://www.nuget.org/packages/sixlabors.imagesharp/) - HIGH confidence
- [Blazor.WebAudio (Kristoffer Strube)](https://github.com/KristofferStrube/Blazor.WebAudio) - MEDIUM confidence, featured on Microsoft shows
- [NesContainers (ClusterM)](https://github.com/ClusterM/nes-containers) - HIGH confidence (evaluated and rejected)
- [Blazor JS Interop Best Practices](https://learn.microsoft.com/en-us/aspnet/core/blazor/performance/javascript-interoperability?view=aspnetcore-10.0) - HIGH confidence, official Microsoft docs
- [SkiaSharp.Views.Blazor NuGet](https://www.nuget.org/packages/SkiaSharp.Views.Blazor) - HIGH confidence (evaluated and rejected)
