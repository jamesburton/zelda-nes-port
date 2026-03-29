using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ZeldaGame.Game.World;

namespace ZeldaGame.Data;

/// <summary>
/// Loads all Phase 1 decoder output (JSON + PNG sprite sheets) at startup.
/// Builds TileLookup from sprite atlas + palettes.
/// All loading happens during Loading game state.
/// </summary>
public sealed class GameDataLoader
{
    private readonly HttpClient _httpClient;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public GameDataLoader(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // Loaded data properties
    public ScreenEntry[]? Screens { get; private set; }
    public QuestFile? Quest1 { get; private set; }
    public QuestFile? Quest2 { get; private set; }
    public PaletteData[]? Palettes { get; private set; }
    public TileLookup? TileLookup { get; private set; }
    public MetatileData? Metatiles { get; private set; }
    public byte[]? RawTileIndices { get; private set; }
    public int RawTileCount { get; private set; }
    public MetatileData? MetatilesFromJson { get; private set; }
    public CavesFile? CavesData { get; private set; }
    public ManifestFile? Manifest { get; private set; }
    public bool IsLoaded { get; private set; }

    /// <summary>
    /// Index where sprite tiles start in the combined tile array.
    /// Background tiles occupy indices 0 to SpriteTileOffset-1.
    /// </summary>
    public int SpriteTileOffset { get; private set; }

    /// <summary>
    /// Palette index where sprite palettes start.
    /// Background palettes occupy indices 0 to SpritePaletteOffset-1.
    /// </summary>
    public int SpritePaletteOffset { get; private set; }

    /// <summary>
    /// Loads all game data from wwwroot/game-data/.
    /// Returns true on success.
    /// </summary>
    public async Task<bool> LoadAllAsync()
    {
        try
        {
            // 1. Load manifest to discover files
            Manifest = await LoadJsonAsync<ManifestFile>("game-data/manifest.json");

            // 2. Load all JSON data in parallel
            var screensTask = LoadJsonAsync<ScreensFile>("game-data/overworld/screens.json");
            var quest1Task = LoadJsonAsync<QuestFile>("game-data/dungeons/quest1.json");
            var quest2Task = LoadJsonAsync<QuestFile>("game-data/dungeons/quest2.json");
            var palettesTask = LoadPalettesAsync("game-data/graphics/palettes.json");
            var tilesTask = LoadTilesAsync("game-data/graphics/tiles.json");
            var metatilesTask = LoadJsonAsync<MetatilesFile>("game-data/graphics/metatiles.json");
            var cavesTask = LoadJsonAsync<CavesFile>("game-data/items/caves.json");

            await Task.WhenAll(screensTask, quest1Task, quest2Task, palettesTask, tilesTask, metatilesTask, cavesTask);

            var screensFile = await screensTask;
            Screens = screensFile?.Screens;
            Quest1 = await quest1Task;
            Quest2 = await quest2Task;
            CavesData = await cavesTask;

            // 2b. Apply palette data (supports both structured and emulator flat formats)
            var palettesResult = await palettesTask;
            if (palettesResult != null)
            {
                Palettes = palettesResult.Value.Palettes;
                SpritePaletteOffset = palettesResult.Value.SpritePaletteOffset;
            }
            else
            {
                SpritePaletteOffset = 4;
            }

            // 3. Apply tile data (supports both structured and emulator flat formats)
            var tilesResult = await tilesTask;
            if (tilesResult != null)
            {
                RawTileIndices = tilesResult.Value.RawTileIndices;
                RawTileCount = tilesResult.Value.RawTileCount;
                SpriteTileOffset = tilesResult.Value.SpriteTileOffset;
            }

            // 4. Build metatile definitions from JSON or fall back to defaults
            var metatilesFile = await metatilesTask;
            if (metatilesFile?.Metatiles != null && metatilesFile.Metatiles.Length > 0)
            {
                var defs = metatilesFile.Metatiles.Select(m => new MetatileDefinition
                {
                    TopLeft = m.Tl,
                    TopRight = m.Tr,
                    BottomLeft = m.Bl,
                    BottomRight = m.Br,
                    PaletteIndex = m.Palette,
                    Collision = MetatileData.GetDefaultCollision(m.Id)
                }).ToArray();
                MetatilesFromJson = new MetatileData(defs);
                Metatiles = MetatilesFromJson;
            }
            else
            {
                Metatiles = MetatileData.CreateDefault();
            }

            // 5. Build TileLookup (will be populated when sprite sheets load via JS)
            TileLookup = new TileLookup();

            // Note: Full tile lookup building requires sprite sheet pixel data
            // which arrives asynchronously via JS interop. The TileLookup will
            // be built when OnSpriteSheetLoaded is called.

            IsLoaded = true;
            return true;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"GameDataLoader: Failed to load game data: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Called when sprite sheet pixel data arrives from JS interop.
    /// Builds the SpriteAtlas and pre-computes the TileLookup.
    /// </summary>
    public void BuildTileLookup(byte[] spritePixelIndices, int tileCount)
    {
        if (Palettes == null || TileLookup == null) return;

        var atlas = new SpriteAtlas(spritePixelIndices, tileCount);
        TileLookup.PreComputeAll(atlas, Palettes);
    }

    /// <summary>
    /// Returns true if the palette context string indicates sprite palettes.
    /// </summary>
    private static bool IsSpriteContext(string context)
    {
        return context.Contains("Sprite", StringComparison.OrdinalIgnoreCase)
            || context.Contains("sprite", StringComparison.Ordinal);
    }

    /// <summary>Result type for palette loading.</summary>
    private readonly record struct PaletteLoadResult(PaletteData[] Palettes, int SpritePaletteOffset);

    /// <summary>Result type for tile loading.</summary>
    private readonly record struct TileLoadResult(byte[] RawTileIndices, int RawTileCount, int SpriteTileOffset);

    /// <summary>
    /// Loads palettes from JSON, supporting both the structured PalettesFile format
    /// and the emulator's flat string[][] format (8 palettes of 4 hex colors).
    /// </summary>
    private async Task<PaletteLoadResult?> LoadPalettesAsync(string path)
    {
        try
        {
            // Try structured format first
            var structured = await _httpClient.GetFromJsonAsync<PalettesFile>(path, JsonOptions);
            if (structured?.PaletteSets != null && structured.PaletteSets.Length > 0)
            {
                var sorted = structured.PaletteSets
                    .OrderBy(p => IsSpriteContext(p.Context) ? 1 : 0)
                    .ToArray();
                int bgCount = sorted.Count(p => !IsSpriteContext(p.Context));
                int offset = bgCount > 0 ? bgCount * 4 : 4;
                return new PaletteLoadResult(sorted, offset);
            }
        }
        catch { /* Fall through to flat format */ }

        try
        {
            // Try emulator flat format: string[][] (8 palettes, 4 hex colors each)
            var flat = await _httpClient.GetFromJsonAsync<string[][]>(path, JsonOptions);
            if (flat != null && flat.Length > 0)
            {
                // NES PPU: first 4 palettes are background, next 4 are sprite
                int bgPaletteCount = Math.Min(4, flat.Length);
                var bgPalettes = new string[bgPaletteCount][];
                Array.Copy(flat, 0, bgPalettes, 0, bgPaletteCount);

                var bgData = new PaletteData
                {
                    Context = "Overworld",
                    RomOffset = 0,
                    Palettes = bgPalettes
                };

                var result = new List<PaletteData> { bgData };

                if (flat.Length > 4)
                {
                    int spritePaletteCount = Math.Min(4, flat.Length - 4);
                    var spritePalettes = new string[spritePaletteCount][];
                    Array.Copy(flat, 4, spritePalettes, 0, spritePaletteCount);

                    result.Add(new PaletteData
                    {
                        Context = "Sprite",
                        RomOffset = 0,
                        Palettes = spritePalettes
                    });
                }

                return new PaletteLoadResult(result.ToArray(), bgPaletteCount);
            }
        }
        catch { /* No valid palette data */ }

        return null;
    }

    /// <summary>
    /// Loads tiles from JSON, supporting both the structured TilesFile format
    /// and the emulator's flat int[][] format (512 tiles, each 64 pixel indices).
    /// </summary>
    private async Task<TileLoadResult?> LoadTilesAsync(string path)
    {
        try
        {
            // Try structured format first
            var structured = await _httpClient.GetFromJsonAsync<TilesFile>(path, JsonOptions);
            if (structured?.Tables != null && structured.Tables.Length > 0)
            {
                var bgTable = structured.Tables.FirstOrDefault(t => t.TableIndex == 0)
                              ?? structured.Tables[0];
                var spriteTable = structured.Tables.FirstOrDefault(t => t.TableIndex == 1
                                    && t.BankIndex == bgTable.BankIndex)
                              ?? structured.Tables.FirstOrDefault(t => t.TableIndex == 1);

                var allIndices = new List<byte>();
                foreach (var tileBase64 in bgTable.Tiles)
                {
                    allIndices.AddRange(Convert.FromBase64String(tileBase64));
                }

                int spriteTileOffset = bgTable.Tiles.Length;
                int combinedCount = bgTable.Tiles.Length;

                if (spriteTable != null)
                {
                    foreach (var tileBase64 in spriteTable.Tiles)
                    {
                        allIndices.AddRange(Convert.FromBase64String(tileBase64));
                    }
                    combinedCount += spriteTable.Tiles.Length;
                }

                return new TileLoadResult(allIndices.ToArray(), combinedCount, spriteTileOffset);
            }
        }
        catch { /* Fall through to flat format */ }

        try
        {
            // Try emulator flat format: int[][] (512 tiles, each 64 pixels of 2-bit indices)
            var flat = await _httpClient.GetFromJsonAsync<int[][]>(path, JsonOptions);
            if (flat != null && flat.Length > 0)
            {
                // Convert int[][] to flat byte[] (each tile is 64 bytes of 2-bit color indices)
                var allIndices = new byte[flat.Length * 64];
                for (int t = 0; t < flat.Length; t++)
                {
                    for (int p = 0; p < 64 && p < flat[t].Length; p++)
                    {
                        allIndices[t * 64 + p] = (byte)flat[t][p];
                    }
                }

                // Emulator format: indices 0-255 = PT0 (sprites), indices 256-511 = PT1 (background)
                // Sprite tile IDs (0-255) map directly to array indices 0-255, so offset is 0.
                int spriteTileOffset = 0;
                return new TileLoadResult(allIndices, flat.Length, spriteTileOffset);
            }
        }
        catch { /* No valid tile data */ }

        return null;
    }

    private async Task<T?> LoadJsonAsync<T>(string path) where T : class
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<T>(path, JsonOptions);
        }
        catch (HttpRequestException)
        {
            Console.Error.WriteLine($"GameDataLoader: Could not load {path}");
            return null;
        }
    }
}

/// <summary>
/// Root wrapper for manifest.json deserialization.
/// </summary>
public sealed class ManifestFile
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("romFile")]
    public string RomFile { get; set; } = "";

    [JsonPropertyName("generatedAt")]
    public string GeneratedAt { get; set; } = "";

    [JsonPropertyName("files")]
    public ManifestEntry[] Files { get; set; } = Array.Empty<ManifestEntry>();
}

public sealed class ManifestEntry
{
    [JsonPropertyName("path")]
    public string Path { get; set; } = "";

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("domain")]
    public string Domain { get; set; } = "";

    [JsonPropertyName("size")]
    public long Size { get; set; }
}

/// <summary>
/// Root wrapper for tiles.json deserialization.
/// </summary>
public sealed class TilesFile
{
    [JsonPropertyName("tables")]
    public TileTableEntry[] Tables { get; set; } = Array.Empty<TileTableEntry>();
}

public sealed class TileTableEntry
{
    [JsonPropertyName("bankIndex")]
    public int BankIndex { get; set; }

    [JsonPropertyName("tableIndex")]
    public int TableIndex { get; set; }

    [JsonPropertyName("tileCount")]
    public int TileCount { get; set; }

    [JsonPropertyName("tiles")]
    public string[] Tiles { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Root wrapper for metatiles.json deserialization.
/// </summary>
public sealed class MetatilesFile
{
    [JsonPropertyName("metatiles")]
    public MetatileEntry[] Metatiles { get; set; } = Array.Empty<MetatileEntry>();
}

public sealed class MetatileEntry
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("tl")]
    public int Tl { get; set; }

    [JsonPropertyName("tr")]
    public int Tr { get; set; }

    [JsonPropertyName("bl")]
    public int Bl { get; set; }

    [JsonPropertyName("br")]
    public int Br { get; set; }

    [JsonPropertyName("palette")]
    public int Palette { get; set; }

    [JsonPropertyName("collision")]
    public string Collision { get; set; } = "Walkable";
}
