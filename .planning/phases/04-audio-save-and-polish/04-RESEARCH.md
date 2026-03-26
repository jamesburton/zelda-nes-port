# Phase 4: Audio, Save, and Polish - Research

**Researched:** 2026-03-26
**Domain:** Web Audio API NES APU synthesis, localStorage persistence, title/file-select UI
**Confidence:** HIGH

## Summary

Phase 4 completes the game by adding audio synthesis (music + SFX via Web Audio API), save/continue persistence (localStorage via JSInterop), and the title screen / file select flow. The project already has a well-established JSImport/JSExport pattern for C#-to-JS communication, a tick-driven 60fps game loop, and a GameState mode machine that dispatches Update/Render per mode. All three subsystems (audio, save, title) follow the same architectural pattern: C# drives logic, JS handles browser APIs.

The decoder-extracted `sequences.json` has 10 tracks and 24 SFX, but analysis shows the data is sparse -- the Overworld track has only 2 Triangle events, and the Title track has 2 events. This means hardcoded note sequences are required for the key tracks (Overworld, Dungeon, Title). SFX data is slightly better but still needs curated parameters. The NES APU has 4 channels (2 pulse with variable duty cycle, 1 triangle, 1 noise) and the Web Audio API can faithfully reproduce all four using OscillatorNode with PeriodicWave for pulse duty cycles, a plain "triangle" oscillator, and AudioBufferSourceNode for noise.

**Primary recommendation:** Build a tick-driven MusicEngine in C# that sends frequency/volume/channel commands to a JS AudioManager via JSInterop each frame. Use PeriodicWave with Fourier coefficients to create NES-accurate 12.5%/25%/50%/75% duty cycle pulse waves. Hardcode the key music tracks as note arrays in C# since decoder data is insufficient.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- Web Audio API oscillators emulating NES APU: 2 OscillatorNodes (square/pulse), 1 OscillatorNode (triangle), 1 AudioBufferSource (noise). DMC channel skipped for v1
- C# drives note sequences via JSInterop, JS manages AudioContext and nodes
- Tick-driven from game loop: music engine ticks each frame (60fps), reads sequence data (note, duration, volume per channel), sends frequency/volume changes to JS audio nodes
- Mute toggle (M key) + volume slider in minimal settings overlay. Music and SFX volumes independent
- NES-faithful title screen sequence: black -> logo appears -> waterfall animation loops -> story text scrolls -> demo mode -> loops back to logo. Press Start at any point -> file select
- Title screen music plays during the sequence
- Demo mode included: AI walks a short pre-scripted overworld segment as attract mode
- NES 3-slot file select: shows player name, heart count, death count per slot. Cursor to select. Register (new) or Eliminate (delete)
- Name entry screen with letter grid. Entering "ZELDA" starts Second Quest (from Phase 3)
- localStorage with JSON: 3 slots keyed as zelda_save_1/2/3. Synchronous reads, ~1KB per slot
- NES-faithful save data: player name, heart containers, inventory, triforce pieces, dungeon completion flags, death count, current quest
- Does NOT persist: current position, rupees, keys, bombs (NES resets these on continue)
- NES-faithful channel sharing: SFX temporarily steal a music channel. When SFX ends, music resumes on that channel
- Full NES SFX set (~25+ effects): sword swing, sword beam, shield deflect, enemy hit, enemy death, Link damage, item pickup, bomb, arrow, boomerang, candle, key, door, stairs, secret found, recorder, low health beep, menu cursor, text display, game over, triforce get, fairy, rupee clink
- Low-health warning: continuous repeating beep on pulse channel when Link has 1 heart or less

### Claude's Discretion
- Exact NES APU fidelity level (recognizable NES character is the bar, not exact emulation)
- Save timing details (NES-faithful on continue/quit recommended)
- Demo mode scripted path (simple pre-defined input sequence)
- Volume slider UI design (minimal overlay)
- SFX priority when multiple effects trigger simultaneously
- Which decoder audio sequence data is usable vs needs hardcoded note sequences

### Deferred Ideas (OUT OF SCOPE)
None -- this is the final phase
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|-----------------|
| AUDIO-01 | Overworld, dungeon, and title screen music plays from extracted sequence data | Web Audio API PeriodicWave for NES pulse channels, hardcoded note arrays (decoder data insufficient), tick-driven MusicEngine |
| AUDIO-02 | Sound effects play for sword, damage, item pickup, menu, and other game events | SFX system with channel-stealing, event-based API, ~25 curated SFX definitions |
| AUDIO-03 | Audio synthesis matches NES APU characteristics (2 pulse + triangle + noise channels) | PeriodicWave Fourier coefficients for 12.5%/25%/50%/75% duty cycles, triangle oscillator, noise via AudioBufferSourceNode |
| INPUT-03 | Title screen and file select screen functional | New GameMode.TitleScreen/FileSelect states, tile-based rendering reusing HUD patterns, name entry with letter grid |
| INPUT-04 | Save/continue persists game state to browser storage | localStorage via JSInterop, 3-slot JSON save, NES-faithful data subset |
</phase_requirements>

## Standard Stack

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| Web Audio API | Browser native | NES APU synthesis (oscillators, gain, noise) | Only browser audio API; zero dependencies |
| OscillatorNode + PeriodicWave | Browser native | Pulse channels with NES duty cycles (12.5/25/50/75%) | PeriodicWave Fourier series is the correct way to create variable duty cycle pulses |
| AudioBufferSourceNode | Browser native | Noise channel (white/metallic noise via generated buffer) | LFSR noise requires sample-level control |
| GainNode | Browser native | Per-channel volume + master volume + mute | Standard Web Audio gain control |
| localStorage | Browser native | Save game persistence | Synchronous, simple, ~5MB quota, perfect for ~1KB save slots |

### Supporting
| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| System.Text.Json | .NET 10 built-in | Serialize/deserialize save data and load sequence JSON | Already used throughout project for JSON data loading |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| localStorage | IndexedDB | More storage but async API adds complexity; 3KB total save data doesn't need it |
| PeriodicWave Fourier | WaveShaperNode | Buzzier sound from perfect square edges; Fourier is more musically accurate |
| Hardcoded note sequences | Decoder sequences.json only | Decoder data has 2 events for Overworld -- unusable as sole source |

**No additional packages needed.** Everything uses browser-native APIs and existing .NET built-ins.

## Architecture Patterns

### Recommended Project Structure
```
ZeldaGame/
├── Engine/
│   ├── JsInterop.cs          # EXTEND: Add audio + localStorage JSImport methods
│   └── GameLoop.cs            # EXTEND: Call MusicEngine.Tick() alongside Update
├── Audio/
│   ├── MusicEngine.cs         # Tick-driven music sequencer (C# side)
│   ├── SfxEngine.cs           # Sound effect triggering with channel-stealing
│   ├── AudioManager.cs        # Facade coordinating MusicEngine + SfxEngine
│   ├── NesApu.cs              # Channel state model (4 channels, current freq/vol/duty)
│   ├── MusicData.cs           # Hardcoded note sequences for all tracks
│   └── SfxData.cs             # Hardcoded SFX parameter definitions
├── Game/
│   ├── GameState.cs           # EXTEND: Add TitleScreen, FileSelect, NameEntry modes
│   ├── Title/
│   │   ├── TitleScreen.cs     # Title sequence state machine (logo, waterfall, scroll, demo)
│   │   ├── FileSelectScreen.cs # 3-slot file select with cursor
│   │   ├── NameEntryScreen.cs # Letter grid name input
│   │   └── DemoPlayback.cs    # Pre-scripted input sequence for attract mode
│   └── Save/
│       ├── SaveManager.cs     # Load/save/delete save slots
│       └── SaveData.cs        # Serializable save slot model
└── wwwroot/
    └── js/
        └── game-interop.js    # EXTEND: Add audioManager object with Web Audio API
```

### Pattern 1: Tick-Driven Music Engine
**What:** MusicEngine.Tick() called every frame from GameLoop. Decrements note duration counters, advances to next note when duration expires, sends frequency/volume changes to JS via JSInterop.
**When to use:** Always -- music must stay synced with game loop.
**Example:**
```csharp
// MusicEngine.cs - called from GameLoop.Tick()
public void Tick()
{
    if (!_playing) return;

    for (int ch = 0; ch < 4; ch++)
    {
        if (_channelState[ch].SfxActive) continue; // SFX has stolen this channel

        _channelState[ch].FramesRemaining--;
        if (_channelState[ch].FramesRemaining <= 0)
        {
            AdvanceNote(ch);
            var note = _channelState[ch].CurrentNote;
            // Send to JS: channel, frequency, volume, duty cycle
            JsInterop.SetChannelState(ch, note.Frequency, note.Volume, note.DutyCycle);
        }
    }
}
```

### Pattern 2: Channel-Stealing SFX
**What:** SFX temporarily takes over a music channel. Music engine skips that channel while SFX plays. When SFX finishes, music resumes.
**When to use:** Every SFX trigger.
**Example:**
```csharp
// SfxEngine.cs
public void PlaySfx(SfxId sfx)
{
    var def = SfxData.Get(sfx);
    int targetChannel = def.PreferredChannel; // e.g., Pulse2 for most SFX

    // Check priority: higher priority SFX can interrupt lower
    if (_activeEffects[targetChannel] != null &&
        _activeEffects[targetChannel].Priority > def.Priority)
        return;

    _activeEffects[targetChannel] = new ActiveSfx(def);
    _musicEngine.StealChannel(targetChannel);
}

public void Tick()
{
    for (int ch = 0; ch < 4; ch++)
    {
        if (_activeEffects[ch] == null) continue;

        _activeEffects[ch].FramesRemaining--;
        if (_activeEffects[ch].FramesRemaining <= 0)
        {
            // Advance to next SFX frame or finish
            if (!_activeEffects[ch].Advance())
            {
                _activeEffects[ch] = null;
                _musicEngine.ReleaseChannel(ch);
            }
        }
        // Update JS audio node for this channel
        JsInterop.SetChannelState(ch, ...);
    }
}
```

### Pattern 3: JSInterop Audio Bridge (matching existing pixel buffer pattern)
**What:** C# sends audio commands via JSImport, JS manages AudioContext lifecycle and nodes.
**When to use:** All audio operations.
**Example:**
```csharp
// JsInterop.cs additions
[JSImport("gameInterop.initAudio", "GameInterop")]
public static partial void InitAudio();

[JSImport("gameInterop.setChannel", "GameInterop")]
public static partial void SetChannel(int channel, double frequency, double volume, int dutyCycle);

[JSImport("gameInterop.setMasterVolume", "GameInterop")]
public static partial void SetMasterVolume(double volume);

[JSImport("gameInterop.setMuted", "GameInterop")]
public static partial void SetMuted(bool muted);
```

```javascript
// game-interop.js additions
let audioCtx = null;
let channels = []; // {osc, gain, type}

gameInterop.initAudio() {
    audioCtx = new AudioContext();
    // Create 4 channels: pulse1, pulse2, triangle, noise
    for (let i = 0; i < 3; i++) { // oscillator channels
        const osc = audioCtx.createOscillator();
        const gain = audioCtx.createGain();
        osc.connect(gain);
        gain.connect(audioCtx.destination);
        gain.gain.value = 0;
        osc.start();
        channels.push({ osc, gain, type: i < 2 ? 'pulse' : 'triangle' });
    }
    // Noise channel: AudioBufferSourceNode with generated noise
    // ...
}
```

### Pattern 4: Save Data via JSInterop
**What:** SaveManager calls JSImport methods for localStorage.getItem/setItem/removeItem.
**When to use:** Load on boot, save on continue/game-over/quit.
**Example:**
```csharp
// JsInterop.cs
[JSImport("gameInterop.loadSave", "GameInterop")]
public static partial string? LoadSave(int slot);

[JSImport("gameInterop.writeSave", "GameInterop")]
public static partial void WriteSave(int slot, string json);

[JSImport("gameInterop.deleteSave", "GameInterop")]
public static partial void DeleteSave(int slot);
```

```javascript
// game-interop.js
gameInterop.loadSave(slot) {
    return localStorage.getItem(`zelda_save_${slot}`);
},
gameInterop.writeSave(slot, json) {
    localStorage.setItem(`zelda_save_${slot}`, json);
},
gameInterop.deleteSave(slot) {
    localStorage.removeItem(`zelda_save_${slot}`);
}
```

### Pattern 5: GameState Mode Extension
**What:** Add TitleScreen, FileSelect, NameEntry modes to the existing GameMode enum and GameState switch dispatch.
**When to use:** Game boot flow.
**Example:**
```csharp
public enum GameMode
{
    TitleScreen,    // NEW: title sequence (logo, waterfall, text, demo)
    FileSelect,     // NEW: 3-slot selection
    NameEntry,      // NEW: letter grid for new game
    Loading,
    Playing,
    ScrollTransition,
    CascadeWipe,
    Paused,
    Dead,
    Inventory,
    InventoryTransition,
    GameOver
}
```

### Anti-Patterns to Avoid
- **Creating AudioContext on page load:** Browser autoplay policy will suspend it. Must create/resume on first user gesture (keypress or click).
- **Sending individual parameter changes per channel per frame:** Batch all 4 channels into a single JSInterop call to minimize interop overhead.
- **Using IJSRuntime instead of JSImport/JSExport:** Project uses the zero-overhead JSImport pattern. Do not introduce IJSRuntime.
- **Storing mutable game state in save data:** NES resets position, rupees, keys, bombs on continue. Save only persistent state.
- **Decoding music from sequences.json at runtime:** The decoder data is too sparse. Hardcode note arrays directly in C#.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Pulse wave duty cycles | Custom sample generation | PeriodicWave with Fourier coefficients | Mathematically correct, GPU-accelerated by browser, handles bandlimiting |
| Noise generation | Real-time LFSR in C# | Pre-generated noise AudioBuffer in JS | AudioBufferSourceNode with looping buffer is simpler and avoids per-sample JSInterop |
| JSON serialization | Manual string building | System.Text.Json JsonSerializer | Already used in project, handles all edge cases |
| Note frequency lookup | Runtime calculation | Static readonly frequency table array | NES APU has fixed NTSC frequency formula: f = 1789773 / (16 * (period + 1)) |
| AudioContext lifecycle | Manual state tracking | audioCtx.state check + resume() on gesture | Browser handles suspend/resume; just call resume() on first input |

**Key insight:** The Web Audio API handles all the hard signal processing. C# only needs to send frequency/volume/duty-cycle commands at 60fps. Do not try to generate audio samples in C# and transfer them.

## Common Pitfalls

### Pitfall 1: AudioContext Autoplay Policy
**What goes wrong:** AudioContext created before user interaction stays "suspended". No sound plays.
**Why it happens:** Chrome/Firefox/Safari autoplay policy requires user gesture before audio can start.
**How to avoid:** Create AudioContext lazily on first keypress. In the existing keydown handler in game-interop.js, add `if (!audioCtx) initAudio(); else if (audioCtx.state === 'suspended') audioCtx.resume();`
**Warning signs:** Audio works in dev (localhost may be exempt) but not in production.

### Pitfall 2: Oscillator Scheduling Jitter
**What goes wrong:** Music sounds uneven, notes start/stop at wrong times.
**Why it happens:** Using setTimeout or rAF timing for note changes instead of Web Audio API's precise scheduling.
**How to avoid:** For a tick-driven engine (our case), set frequency/volume immediately on each tick. The game loop is already 60fps via rAF, which is sufficient for NES-style music. Do NOT try to use AudioParam scheduling (setValueAtTime) -- it complicates the tick-driven model and fights with the game loop.
**Warning signs:** Notes sound rushed or delayed relative to gameplay.

### Pitfall 3: GainNode Click/Pop on Frequency Changes
**What goes wrong:** Audible clicks when changing oscillator frequency.
**Why it happens:** Discontinuity in waveform when frequency changes abruptly.
**How to avoid:** Use `osc.frequency.setTargetAtTime(freq, audioCtx.currentTime, 0.003)` with a tiny time constant instead of `osc.frequency.value = freq`. This smooths transitions without audible latency.
**Warning signs:** Crackling/popping sounds especially during fast melodic passages.

### Pitfall 4: Channel Stealing Race Conditions
**What goes wrong:** SFX and music fight over the same channel, causing audio glitches.
**Why it happens:** SFX starts on a channel while music is about to update it in the same tick.
**How to avoid:** Process SFX BEFORE music in each tick. SFX sets a "stolen" flag, music engine skips stolen channels.
**Warning signs:** Brief music notes during SFX playback, or SFX getting cut short.

### Pitfall 5: Save Data Schema Evolution
**What goes wrong:** Changing save format breaks existing saves.
**Why it happens:** Adding/removing fields from SaveData without versioning.
**How to avoid:** Include a `version` field in save JSON. On load, check version and migrate if needed.
**Warning signs:** JSON deserialization errors after code changes.

### Pitfall 6: PeriodicWave Memory Leak
**What goes wrong:** Creating new PeriodicWave objects every time duty cycle changes.
**Why it happens:** NES pulse channels change duty cycle per-note sometimes.
**How to avoid:** Pre-create 4 PeriodicWave objects (one per duty cycle: 12.5%, 25%, 50%, 75%) during init. Switch between them with `osc.setPeriodicWave(prebuiltWaves[dutyCycle])`.
**Warning signs:** Memory usage grows over time, eventually audio breaks.

### Pitfall 7: Title Screen Skipping Game Initialization
**What goes wrong:** Game data not loaded when transitioning from title to gameplay.
**Why it happens:** Loading was previously tied to the Loading mode, which is now bypassed by TitleScreen.
**How to avoid:** Data loading must happen before/during TitleScreen (show title while loading). TitleScreen -> FileSelect -> Playing transition must ensure all game data is ready.
**Warning signs:** Null reference errors when starting a new game from file select.

## Code Examples

### NES APU Frequency Table (NTSC)
```csharp
// Source: https://www.nesdev.org/wiki/APU_period_table
// Formula: frequency = 1789773.0 / (16.0 * (period + 1))
// Notes A1 through C8, covering the full NES range
public static class NesFrequencyTable
{
    // MIDI note number -> frequency (Hz)
    // NES pulse range: A1 (55Hz) to ~B7 (3951Hz practical)
    // NES triangle plays one octave lower than pulse for same period
    public static readonly double[] NoteFrequencies = new double[]
    {
        // Octave 1: A1-B1
        55.00, 58.27, 61.74,
        // Octave 2: C2-B2
        65.41, 69.30, 73.42, 77.78, 82.41, 87.31, 92.50, 98.00, 103.83,
        110.00, 116.54, 123.47,
        // Octave 3: C3-B3
        130.81, 138.59, 146.83, 155.56, 164.81, 174.61, 185.00, 196.00, 207.65,
        220.00, 233.08, 246.94,
        // Octave 4: C4-B4
        261.63, 277.18, 293.66, 311.13, 329.63, 349.23, 369.99, 392.00, 415.30,
        440.00, 466.16, 493.88,
        // Octave 5: C5-B5
        523.25, 554.37, 587.33, 622.25, 659.26, 698.46, 739.99, 783.99, 830.61,
        880.00, 932.33, 987.77,
        // Octave 6: C6-B6
        1046.50, 1108.73, 1174.66, 1244.51, 1318.51, 1396.91, 1479.98, 1567.98,
        1661.22, 1760.00, 1864.66, 1975.53,
    };
}
```

### PeriodicWave Duty Cycle Creation (JavaScript)
```javascript
// Source: https://www.danblack.co/blog/variable-duty-cycle-square-wave
// Pre-create all 4 NES duty cycle waveforms
function createNesWaves(audioCtx) {
    const dutyCycles = [0.125, 0.25, 0.5, 0.75];
    const harmonics = 64;
    const waves = {};

    dutyCycles.forEach(dc => {
        const real = new Float32Array(harmonics);
        const imag = new Float32Array(harmonics);
        real[0] = 2 * dc - 1;
        imag[0] = 0;
        for (let n = 1; n < harmonics; n++) {
            real[n] = 0;
            imag[n] = (2 / (n * Math.PI)) * Math.sin(n * dc * Math.PI * 2);
        }
        waves[dc] = audioCtx.createPeriodicWave(real, imag, { disableNormalization: false });
    });

    return waves;
}
```

### Noise Channel Implementation (JavaScript)
```javascript
// Generate NES-style noise buffer using LFSR
function createNoiseBuffer(audioCtx, lengthSeconds = 2) {
    const sampleRate = audioCtx.sampleRate;
    const length = sampleRate * lengthSeconds;
    const buffer = audioCtx.createBuffer(1, length, sampleRate);
    const data = buffer.getChannelData(0);

    // NES LFSR noise: 15-bit shift register
    let lfsr = 1;
    for (let i = 0; i < length; i++) {
        // Feedback bit: XOR of bits 0 and 1 (normal mode)
        const feedback = (lfsr & 1) ^ ((lfsr >> 1) & 1);
        lfsr = (lfsr >> 1) | (feedback << 14);
        data[i] = (lfsr & 1) ? 1.0 : -1.0;
    }

    return buffer;
}
```

### Save Data Model
```csharp
public sealed class SaveData
{
    public int Version { get; set; } = 1;
    public string PlayerName { get; set; } = "";
    public int MaxHP { get; set; } = 6; // Heart containers (half-hearts)
    public int DeathCount { get; set; }
    public int QuestNumber { get; set; } = 1;

    // Inventory (persistent items only)
    public int SwordLevel { get; set; }
    public bool HasBoomerang { get; set; }
    public bool HasMagicalBoomerang { get; set; }
    public bool HasBow { get; set; }
    public bool HasSilverArrow { get; set; }
    public int MaxBombs { get; set; } = 8;
    public bool HasBlueCandle { get; set; }
    public bool HasRedCandle { get; set; }
    public bool HasWand { get; set; }
    public bool HasBook { get; set; }
    public bool HasRaft { get; set; }
    public bool HasLadder { get; set; }
    public bool HasStepladder { get; set; }
    public bool HasRecorder { get; set; }
    public bool HasPowerBracelet { get; set; }
    public bool HasBlueRing { get; set; }
    public bool HasRedRing { get; set; }
    public bool HasMagicShield { get; set; }
    public bool HasMagicKey { get; set; }
    public bool HasLetter { get; set; }
    public bool HasFood { get; set; }

    // Progression
    public HashSet<int> TriforcePieces { get; set; } = new();
    public HashSet<int> CompletedDungeons { get; set; } = new();

    // NOT saved (NES resets on continue): position, rupees, keys, bombs, potions
}
```

### AudioContext Resume on User Gesture
```javascript
// Add to existing keydown handler in game-interop.js
document.addEventListener("keydown", (e) => {
    e.preventDefault();

    // Resume audio on first interaction (autoplay policy)
    if (audioCtx && audioCtx.state === 'suspended') {
        audioCtx.resume();
    }

    dotnetExports.OnKeyDown(e.keyCode);
});
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| IJSRuntime audio interop | JSImport/JSExport (zero-overhead) | .NET 7+ | No async overhead for audio calls |
| ScriptProcessorNode | AudioWorklet | Chrome 66+ (2018) | Not needed here -- we use oscillators, not custom processing |
| Immediate frequency.value set | setTargetAtTime with small tau | Always best practice | Eliminates click/pop artifacts |
| No autoplay policy | AudioContext requires user gesture | Chrome 71+ (2018) | Must handle suspended state |

**Deprecated/outdated:**
- `ScriptProcessorNode`: Deprecated in favor of AudioWorklet. Not relevant here since we use OscillatorNode.
- `webkitAudioContext`: Ancient Safari prefix. Modern Safari uses `AudioContext`.

## Open Questions

1. **Decoder sequence data usability**
   - What we know: sequences.json has 10 tracks, but most have 2-3 events per channel. Triforce/Ending tracks have ~31 events which might be partially usable.
   - What's unclear: Whether any decoder data provides useful musical information or if it's all noise from heuristic scanning.
   - Recommendation: Hardcode all key tracks (Overworld, Dungeon, Title, GameOver). Attempt to use decoder data for Triforce/Ending fanfares as a starting point, but validate against known note sequences.

2. **NES Zelda exact note sequences**
   - What we know: MIDI files and sheet music exist online for all Zelda tracks. The overworld theme key/tempo/structure is well-documented.
   - What's unclear: Exact NES APU register values for each note.
   - Recommendation: Transcribe from MIDI/sheet music into the C# note array format. Use NES frequency table for pitch mapping. This produces recognizable music without needing exact ROM data.

3. **Demo mode input sequence**
   - What we know: NES Zelda has an attract mode where Link walks around the overworld.
   - What's unclear: Exact path and timing of the original demo.
   - Recommendation: Script a simple 15-20 second path through a few overworld screens. This is Claude's discretion area.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xunit 2.9.3 + FluentAssertions 8.9.0 |
| Config file | ZeldaGame.Tests.csproj (exists) |
| Quick run command | `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests/ --filter "Category=Phase4" -x` |
| Full suite command | `dotnet test ZeldaDecoder/tests/` |

### Phase Requirements -> Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| AUDIO-01 | MusicEngine ticks and advances notes | unit | `dotnet test --filter "FullyQualifiedName~MusicEngineTests"` | No - Wave 0 |
| AUDIO-01 | Track switching (overworld/dungeon/title) | unit | `dotnet test --filter "FullyQualifiedName~MusicEngineTests.TrackSwitch"` | No - Wave 0 |
| AUDIO-02 | SFX triggers and channel stealing | unit | `dotnet test --filter "FullyQualifiedName~SfxEngineTests"` | No - Wave 0 |
| AUDIO-02 | SFX priority resolution | unit | `dotnet test --filter "FullyQualifiedName~SfxEngineTests.Priority"` | No - Wave 0 |
| AUDIO-03 | Channel state model (4 channels, freq/vol/duty) | unit | `dotnet test --filter "FullyQualifiedName~NesApuTests"` | No - Wave 0 |
| INPUT-03 | TitleScreen state transitions | unit | `dotnet test --filter "FullyQualifiedName~TitleScreenTests"` | No - Wave 0 |
| INPUT-03 | FileSelect cursor navigation and slot selection | unit | `dotnet test --filter "FullyQualifiedName~FileSelectTests"` | No - Wave 0 |
| INPUT-03 | NameEntry letter grid and ZELDA trigger | unit | `dotnet test --filter "FullyQualifiedName~NameEntryTests"` | No - Wave 0 |
| INPUT-04 | SaveData serialization roundtrip | unit | `dotnet test --filter "FullyQualifiedName~SaveManagerTests"` | No - Wave 0 |
| INPUT-04 | Save/load populates correct fields | unit | `dotnet test --filter "FullyQualifiedName~SaveManagerTests.Fields"` | No - Wave 0 |

### Sampling Rate
- **Per task commit:** `dotnet test ZeldaDecoder/tests/ZeldaGame.Tests/ --filter "Category=Phase4" -x`
- **Per wave merge:** `dotnet test ZeldaDecoder/tests/`
- **Phase gate:** Full suite green before `/gsd:verify-work`

### Wave 0 Gaps
- [ ] `ZeldaGame.Tests/Audio/MusicEngineTests.cs` -- covers AUDIO-01
- [ ] `ZeldaGame.Tests/Audio/SfxEngineTests.cs` -- covers AUDIO-02
- [ ] `ZeldaGame.Tests/Audio/NesApuTests.cs` -- covers AUDIO-03
- [ ] `ZeldaGame.Tests/Game/Title/TitleScreenTests.cs` -- covers INPUT-03
- [ ] `ZeldaGame.Tests/Game/Title/FileSelectTests.cs` -- covers INPUT-03
- [ ] `ZeldaGame.Tests/Game/Title/NameEntryTests.cs` -- covers INPUT-03
- [ ] `ZeldaGame.Tests/Game/Save/SaveManagerTests.cs` -- covers INPUT-04

## Sources

### Primary (HIGH confidence)
- [NESdev Wiki - APU Pulse](https://www.nesdev.org/wiki/APU_Pulse) - Duty cycle sequences, register format, timer formula
- [NESdev Wiki - APU Period Table](https://www.nesdev.org/wiki/APU_period_table) - NTSC frequency/period lookup
- [NESdev Wiki - APU](https://www.nesdev.org/wiki/APU) - Triangle, noise channel specs
- [MDN - OscillatorNode](https://developer.mozilla.org/en-US/docs/Web/API/OscillatorNode) - Web Audio oscillator API
- [MDN - PeriodicWave](https://developer.mozilla.org/en-US/docs/Web/API/PeriodicWave) - Custom waveform creation
- [MDN - BaseAudioContext.createPeriodicWave()](https://developer.mozilla.org/en-US/docs/Web/API/BaseAudioContext/createPeriodicWave) - Fourier coefficient API
- [Chrome Autoplay Policy](https://developer.chrome.com/blog/web-audio-autoplay) - AudioContext resume requirements
- [Dan Black - Variable Duty Cycle Square Waves](https://www.danblack.co/blog/variable-duty-cycle-square-wave) - Fourier series code for NES duty cycles

### Secondary (MEDIUM confidence)
- [Microsoft Learn - JSImport/JSExport](https://learn.microsoft.com/en-us/aspnet/core/blazor/javascript-interoperability/import-export-interop?view=aspnetcore-10.0) - .NET 10 Blazor WASM interop docs
- Project codebase analysis: sequences.json has 10 tracks / 24 SFX but sparse event data (verified by direct inspection)

### Tertiary (LOW confidence)
- NES Zelda exact note sequences: Available as MIDI files online but not verified against ROM data. Transcription will be approximate.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH - Web Audio API and localStorage are well-documented browser standards
- Architecture: HIGH - Follows established project patterns (JSInterop, GameState modes, tick-driven loop)
- Audio synthesis: HIGH - NES APU specs and Web Audio API PeriodicWave approach are well-documented
- Music note data: MEDIUM - Decoder data insufficient, hardcoded sequences will be transcribed from available sources
- Pitfalls: HIGH - Autoplay policy, click artifacts, channel stealing are well-known Web Audio issues

**Research date:** 2026-03-26
**Valid until:** 2026-04-26 (stable domain -- Web Audio API and NES APU specs do not change)
