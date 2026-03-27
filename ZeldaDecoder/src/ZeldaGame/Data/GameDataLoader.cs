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
            var palettesTask = LoadJsonAsync<PalettesFile>("game-data/graphics/palettes.json");
            var tilesTask = LoadJsonAsync<TilesFile>("game-data/graphics/tiles.json");
            var metatilesTask = LoadJsonAsync<MetatilesFile>("game-data/graphics/metatiles.json");
            var cavesTask = LoadJsonAsync<CavesFile>("game-data/items/caves.json");

            await Task.WhenAll(screensTask, quest1Task, quest2Task, palettesTask, tilesTask, metatilesTask, cavesTask);

            var screensFile = await screensTask;
            Screens = screensFile?.Screens;
            Quest1 = await quest1Task;
            Quest2 = await quest2Task;
            CavesData = await cavesTask;

            var palettesFile = await palettesTask;
            if (palettesFile?.PaletteSets != null)
            {
                // Sort palettes so background contexts come before sprite contexts
                var sorted = palettesFile.PaletteSets
                    .OrderBy(p => IsSpriteContext(p.Context) ? 1 : 0)
                    .ToArray();

                // Calculate sprite palette offset (each PaletteData has 4 sub-palettes)
                int bgPaletteCount = sorted.Count(p => !IsSpriteContext(p.Context));
                SpritePaletteOffset = bgPaletteCount > 0 ? bgPaletteCount * 4 : 4;

                Palettes = sorted;
            }
            else
            {
                SpritePaletteOffset = 4; // Default: first PaletteData is bg, sprite starts at 4
            }

            // 3. Load raw tile data from JSON (no PNG extraction needed)
            // Load background (table 0) and sprite (table 1) tiles from best available bank
            var tilesFile = await tilesTask;
            if (tilesFile?.Tables != null && tilesFile.Tables.Length > 0)
            {
                // Find background table (tableIndex 0) and sprite table (tableIndex 1)
                // Prefer bank 0 for back-compat, fall back to first available
                var bgTable = tilesFile.Tables.FirstOrDefault(t => t.TableIndex == 0)
                              ?? tilesFile.Tables[0];
                var spriteTable = tilesFile.Tables.FirstOrDefault(t => t.TableIndex == 1
                                    && t.BankIndex == bgTable.BankIndex)
                              ?? tilesFile.Tables.FirstOrDefault(t => t.TableIndex == 1);

                // Decode base64-encoded tile data and flatten
                var allIndices = new List<byte>();
                foreach (var tileBase64 in bgTable.Tiles)
                {
                    var decoded = Convert.FromBase64String(tileBase64);
                    allIndices.AddRange(decoded);
                }

                SpriteTileOffset = bgTable.Tiles.Length;
                int combinedCount = bgTable.Tiles.Length;

                // Append sprite tiles if available
                if (spriteTable != null)
                {
                    foreach (var tileBase64 in spriteTable.Tiles)
                    {
                        var decoded = Convert.FromBase64String(tileBase64);
                        allIndices.AddRange(decoded);
                    }
                    combinedCount += spriteTable.Tiles.Length;
                }

                RawTileIndices = allIndices.ToArray();
                RawTileCount = combinedCount;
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
