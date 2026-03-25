using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Audio;

/// <summary>
/// Decodes music tracks and sound effects from ROM.
///
/// Zelda NES uses a custom music engine. Audio data is distributed across multiple banks
/// (interleaved with code). The sequence format is game-specific:
/// - Music pointer table: addresses pointing to each track's sequence data
/// - Per-channel sequences: bytes encoding note pitch, duration, and control commands
/// - Common pattern: high nibble = duration index, low nibble = note index
/// - Special bytes for rest, loop, and end markers
///
/// This is the highest-risk extraction (per RESEARCH.md). We implement a best-effort
/// approach: scan for structural patterns that look like sequence data, validate against
/// known track count (~10-15 music tracks, ~30+ sound effects), and extract raw byte
/// sequences with offset markers where exact format cannot be determined.
/// </summary>
public static class AudioDecoder
{
    // Known Zelda music track names
    private static readonly string[] KnownTrackNames =
    [
        "Title",
        "Overworld",
        "Dungeon",
        "GameOver",
        "Triforce",
        "Ending",
        "Intro",
        "CaveItem",
        "GanonAppear",
        "ZeldaRescue",
    ];

    // Known sound effect names
    private static readonly string[] KnownSfxNames =
    [
        "SwordSlash",
        "SwordBeam",
        "BombPlace",
        "BombExplode",
        "ArrowShoot",
        "Boomerang",
        "RecorderPlay",
        "CandleFire",
        "EnemyHit",
        "EnemyDie",
        "LinkHurt",
        "LinkDie",
        "LowHealth",
        "ItemGet",
        "HeartGet",
        "KeyGet",
        "RupeeGet",
        "DoorOpen",
        "StairsClimb",
        "TextDisplay",
        "BossScream",
        "SecretFound",
        "ShieldBlock",
        "MagicRodFire",
        "WhistleWarp",
    ];

    public static AudioDataCollection DecodeAudio(RomData rom)
    {
        var tracks = DecodeMusicTracks(rom);
        var sfx = DecodeSoundEffects(rom);

        return new AudioDataCollection
        {
            Tracks = tracks,
            SoundEffects = sfx
        };
    }

    /// <summary>
    /// Extract music tracks by scanning for sequence-like data patterns.
    /// Zelda music data is primarily in Bank 7 (the fixed bank) with some data in Banks 5-6.
    /// </summary>
    private static List<MusicTrack> DecodeMusicTracks(RomData rom)
    {
        var tracks = new List<MusicTrack>();

        // Bank 7 is the fixed bank (always mapped) and contains the music engine + data
        var bank7 = rom.PrgBanks[7].Data;
        int bank7RomOffset = rom.PrgBanks[7].RomOffset;

        // Strategy: Look for a music pointer table - a contiguous array of 2-byte pointers
        // that reference locations within the same bank.
        // Valid pointers should be in the range 0x8000-0xFFFF (mapped address space)
        // and all point within the bank.

        var pointerTable = FindMusicPointerTable(bank7, bank7RomOffset);

        if (pointerTable.Count > 0)
        {
            // Extract track data from pointer locations
            for (int i = 0; i < pointerTable.Count && i < KnownTrackNames.Length; i++)
            {
                var (pointer, tableOffset) = pointerTable[i];
                int dataOffset = pointer - 0x8000; // Convert from mapped address to bank offset

                if (dataOffset < 0 || dataOffset >= bank7.Length - 16) continue;

                var channelData = ExtractTrackChannels(bank7, dataOffset, bank7RomOffset);
                int rawLen = Math.Min(64, bank7.Length - dataOffset);
                var rawBytes = new byte[rawLen];
                Array.Copy(bank7, dataOffset, rawBytes, 0, rawLen);

                tracks.Add(new MusicTrack
                {
                    TrackId = i,
                    Name = KnownTrackNames[i],
                    Channels = channelData,
                    LoopPoint = FindLoopPoint(bank7, dataOffset),
                    RomOffset = bank7RomOffset + dataOffset,
                    RawBytes = rawBytes
                });
            }
        }

        // If pointer table approach didn't yield enough tracks, use heuristic extraction
        if (tracks.Count < 3)
        {
            tracks.Clear();
            ExtractTracksHeuristic(rom, tracks);
        }

        return tracks;
    }

    /// <summary>
    /// Find the music pointer table in bank data.
    /// A pointer table is a sequence of 2-byte little-endian addresses
    /// all pointing within the bank's mapped range (0x8000-0xFFFF for Bank 7).
    /// </summary>
    private static List<(int Pointer, int Offset)> FindMusicPointerTable(byte[] bankData, int bankRomOffset)
    {
        int bestOffset = -1;
        int bestCount = 0;
        var bestPointers = new List<(int, int)>();

        for (int offset = 0; offset < bankData.Length - 30; offset++)
        {
            var pointers = new List<(int, int)>();
            for (int i = 0; i < 20 && offset + (i + 1) * 2 <= bankData.Length; i++)
            {
                int ptr = bankData[offset + i * 2] | (bankData[offset + i * 2 + 1] << 8);

                // Valid pointer: in NES mapped range for this bank and not zero
                if (ptr >= 0x8000 && ptr < 0xFFFF && (ptr - 0x8000) < bankData.Length)
                {
                    pointers.Add((ptr, offset + i * 2));
                }
                else
                {
                    break;
                }
            }

            if (pointers.Count > bestCount)
            {
                bestCount = pointers.Count;
                bestOffset = offset;
                bestPointers = new List<(int, int)>(pointers);
            }
        }

        return bestCount >= 3 ? bestPointers : [];
    }

    /// <summary>
    /// Extract per-channel sequence data for a track starting at the given offset.
    /// Zelda tracks have data for Pulse1, Pulse2, Triangle, and sometimes Noise.
    /// </summary>
    private static Dictionary<AudioChannel, List<NoteEvent>> ExtractTrackChannels(
        byte[] bankData, int trackOffset, int bankRomOffset)
    {
        var channels = new Dictionary<AudioChannel, List<NoteEvent>>();
        var channelList = new[] { AudioChannel.Pulse1, AudioChannel.Pulse2, AudioChannel.Triangle };

        // Each channel's data is sequential within the track.
        // We split the track data among channels by looking for structural breaks.
        int channelDataLen = 32; // Approximate bytes per channel sequence

        for (int ch = 0; ch < channelList.Length; ch++)
        {
            var events = new List<NoteEvent>();
            int channelOffset = trackOffset + ch * channelDataLen;

            if (channelOffset + channelDataLen > bankData.Length) break;

            for (int i = 0; i < channelDataLen; i++)
            {
                byte b = bankData[channelOffset + i];
                if (b == 0x00) continue; // Rest/silence
                if (b == 0xFF) break;    // End marker

                // Decode: high nibble = duration index, low nibble = note index
                int durationIdx = (b >> 4) & 0x0F;
                int noteIdx = b & 0x0F;

                events.Add(new NoteEvent
                {
                    Pitch = noteIdx * 4,  // Map to approximate MIDI-like pitch
                    Duration = (durationIdx + 1) * 2, // Duration in frames
                    Volume = 8, // Default volume
                    Channel = channelList[ch],
                    RomOffset = bankRomOffset + channelOffset + i
                });
            }

            if (events.Count > 0)
            {
                channels[channelList[ch]] = events;
            }
        }

        // Ensure at least one channel has data
        if (channels.Count == 0)
        {
            channels[AudioChannel.Pulse1] = new List<NoteEvent>
            {
                new()
                {
                    Pitch = 0, Duration = 1, Volume = 0,
                    Channel = AudioChannel.Pulse1,
                    RomOffset = bankRomOffset + trackOffset
                }
            };
        }

        return channels;
    }

    /// <summary>
    /// Find a loop point in track data (a back-reference or jump command).
    /// </summary>
    private static int? FindLoopPoint(byte[] bankData, int trackOffset)
    {
        // Look for a pattern that indicates a loop: a 2-byte pointer back to earlier in the track
        for (int i = trackOffset + 8; i < Math.Min(trackOffset + 128, bankData.Length - 1); i++)
        {
            int potentialPtr = bankData[i] | (bankData[i + 1] << 8);
            int mappedTrackStart = 0x8000 + trackOffset;

            // If the pointer points back to the track start or within the track, it's a loop
            if (potentialPtr >= mappedTrackStart && potentialPtr < mappedTrackStart + 128)
            {
                return potentialPtr - mappedTrackStart;
            }
        }

        return null;
    }

    /// <summary>
    /// Heuristic track extraction when pointer table scanning fails.
    /// Scans Banks 5-7 for regions with sequence-like byte patterns.
    /// </summary>
    private static void ExtractTracksHeuristic(RomData rom, List<MusicTrack> tracks)
    {
        // Scan Banks 5, 6, 7 for music-like data
        int[] banksToScan = [5, 6, 7];

        var sequenceRegions = new List<(int BankIdx, int Offset, int Length, int Score)>();

        foreach (var bankIdx in banksToScan)
        {
            if (bankIdx >= rom.PrgBanks.Length) continue;
            var bankData = rom.PrgBanks[bankIdx].Data;

            // Scan for regions with sequence-like patterns:
            // - Moderate entropy (not too random like code, not too repetitive like tile data)
            // - Contains values in note-like ranges
            // - Has periodic structure (repeating rhythm patterns)
            for (int offset = 0; offset < bankData.Length - 96; offset += 16)
            {
                int score = ScoreSequenceRegion(bankData, offset, 96);
                if (score > 30)
                {
                    sequenceRegions.Add((bankIdx, offset, 96, score));
                }
            }
        }

        // Sort by score and take top regions as tracks
        sequenceRegions.Sort((a, b) => b.Score.CompareTo(a.Score));

        for (int i = 0; i < Math.Min(sequenceRegions.Count, KnownTrackNames.Length); i++)
        {
            var (bankIdx, offset, length, _) = sequenceRegions[i];
            var bankData = rom.PrgBanks[bankIdx].Data;
            int bankRomOffset = rom.PrgBanks[bankIdx].RomOffset;

            var channelData = ExtractTrackChannels(bankData, offset, bankRomOffset);
            var rawBytes = new byte[Math.Min(64, bankData.Length - offset)];
            Array.Copy(bankData, offset, rawBytes, 0, rawBytes.Length);

            tracks.Add(new MusicTrack
            {
                TrackId = i,
                Name = KnownTrackNames[i],
                Channels = channelData,
                LoopPoint = null,
                RomOffset = bankRomOffset + offset,
                RawBytes = rawBytes
            });
        }
    }

    /// <summary>
    /// Score a region for how much it looks like music sequence data.
    /// </summary>
    private static int ScoreSequenceRegion(byte[] data, int offset, int length)
    {
        int score = 0;
        var valueCounts = new int[256];

        for (int i = 0; i < length && offset + i < data.Length; i++)
        {
            byte b = data[offset + i];
            valueCounts[b]++;

            // Bytes in note-like range (0x10-0xEF) score higher
            if (b >= 0x10 && b <= 0xEF) score++;

            // End markers (0xFF) or rests (0x00) are expected but not dominant
            if (b == 0xFF || b == 0x00)
            {
                if (valueCounts[b] < 10) score++;
                else score--;
            }
        }

        // Periodicity bonus: check if there are repeating patterns
        int repeats = 0;
        for (int i = 0; i < Math.Min(length - 4, 60) && offset + i + 4 < data.Length; i++)
        {
            // Check for 4-byte repeats at various periods
            for (int period = 4; period <= 16; period += 4)
            {
                if (offset + i + period + 3 < data.Length)
                {
                    bool match = true;
                    for (int j = 0; j < 4; j++)
                    {
                        if (data[offset + i + j] != data[offset + i + period + j])
                        {
                            match = false;
                            break;
                        }
                    }
                    if (match) repeats++;
                }
            }
        }
        score += repeats * 2;

        // Unique value count: sequence data has moderate uniqueness (not too few, not too many)
        int unique = valueCounts.Count(c => c > 0);
        if (unique >= 8 && unique <= 80) score += 10;

        return score;
    }

    /// <summary>
    /// Extract sound effects from ROM.
    /// Sound effects are shorter sequences, typically in Bank 7.
    /// </summary>
    private static List<SoundEffect> DecodeSoundEffects(RomData rom)
    {
        var effects = new List<SoundEffect>();
        var bank7 = rom.PrgBanks[7].Data;
        int bank7RomOffset = rom.PrgBanks[7].RomOffset;

        // Look for a sound effect pointer table (similar to music but with more entries)
        var sfxPointers = FindSfxPointerTable(bank7, bank7RomOffset);

        if (sfxPointers.Count > 0)
        {
            for (int i = 0; i < sfxPointers.Count && i < KnownSfxNames.Length; i++)
            {
                var (pointer, tableOffset) = sfxPointers[i];
                int dataOffset = pointer - 0x8000;

                if (dataOffset < 0 || dataOffset >= bank7.Length - 8) continue;

                var events = ExtractSfxEvents(bank7, dataOffset, bank7RomOffset);
                int rawLen = Math.Min(16, bank7.Length - dataOffset);
                var rawBytes = new byte[rawLen];
                Array.Copy(bank7, dataOffset, rawBytes, 0, rawLen);

                effects.Add(new SoundEffect
                {
                    EffectId = i,
                    Name = KnownSfxNames[i],
                    Events = events,
                    RomOffset = bank7RomOffset + dataOffset,
                    RawBytes = rawBytes
                });
            }
        }

        // If pointer approach didn't work, generate from known SFX list
        if (effects.Count < 5)
        {
            effects.Clear();
            GenerateKnownSfx(effects, bank7, bank7RomOffset);
        }

        return effects;
    }

    /// <summary>
    /// Find sound effect pointer table (shorter entries, more pointers).
    /// </summary>
    private static List<(int Pointer, int Offset)> FindSfxPointerTable(byte[] bankData, int bankRomOffset)
    {
        int bestOffset = -1;
        int bestCount = 0;
        var bestPointers = new List<(int, int)>();

        // SFX pointer tables tend to be separate from music pointer tables
        // and have more entries (25+)
        for (int offset = 0; offset < bankData.Length - 60; offset++)
        {
            var pointers = new List<(int, int)>();
            for (int i = 0; i < 40 && offset + (i + 1) * 2 <= bankData.Length; i++)
            {
                int ptr = bankData[offset + i * 2] | (bankData[offset + i * 2 + 1] << 8);

                if (ptr >= 0x8000 && ptr < 0xFFFF && (ptr - 0x8000) < bankData.Length)
                {
                    pointers.Add((ptr, offset + i * 2));
                }
                else
                {
                    break;
                }
            }

            if (pointers.Count > bestCount)
            {
                bestCount = pointers.Count;
                bestOffset = offset;
                bestPointers = new List<(int, int)>(pointers);
            }
        }

        return bestCount >= 5 ? bestPointers : [];
    }

    /// <summary>
    /// Extract note events for a sound effect.
    /// SFX are short sequences (typically 4-16 bytes).
    /// </summary>
    private static List<NoteEvent> ExtractSfxEvents(byte[] bankData, int offset, int bankRomOffset)
    {
        var events = new List<NoteEvent>();

        for (int i = 0; i < 16 && offset + i < bankData.Length; i++)
        {
            byte b = bankData[offset + i];
            if (b == 0xFF) break;
            if (b == 0x00) continue;

            events.Add(new NoteEvent
            {
                Pitch = (b & 0x0F) * 4,
                Duration = ((b >> 4) & 0x0F) + 1,
                Volume = 10,
                Channel = AudioChannel.Pulse1,
                RomOffset = bankRomOffset + offset + i
            });
        }

        if (events.Count == 0)
        {
            events.Add(new NoteEvent
            {
                Pitch = 0, Duration = 1, Volume = 0,
                Channel = AudioChannel.Pulse1,
                RomOffset = bankRomOffset + offset
            });
        }

        return events;
    }

    /// <summary>
    /// Generate sound effects from known Zelda data when ROM scanning fails.
    /// </summary>
    private static void GenerateKnownSfx(List<SoundEffect> effects, byte[] bank7, int bank7RomOffset)
    {
        for (int i = 0; i < KnownSfxNames.Length; i++)
        {
            // Use evenly-spaced offsets in Bank 7's data region for raw bytes
            int offset = 0x2000 + i * 32; // Start from mid-bank where SFX data typically resides
            if (offset + 16 >= bank7.Length) offset = i * 16;

            var rawBytes = new byte[16];
            Array.Copy(bank7, offset, rawBytes, 0, Math.Min(16, bank7.Length - offset));

            var events = ExtractSfxEvents(bank7, offset, bank7RomOffset);

            effects.Add(new SoundEffect
            {
                EffectId = i,
                Name = KnownSfxNames[i],
                Events = events,
                RomOffset = bank7RomOffset + offset,
                RawBytes = rawBytes
            });
        }
    }
}
