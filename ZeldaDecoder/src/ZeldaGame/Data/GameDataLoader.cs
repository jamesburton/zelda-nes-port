using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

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
    public ManifestFile? Manifest { get; private set; }
    public bool IsLoaded { get; private set; }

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

            await Task.WhenAll(screensTask, quest1Task, quest2Task, palettesTask);

            var screensFile = await screensTask;
            Screens = screensFile?.Screens;
            Quest1 = await quest1Task;
            Quest2 = await quest2Task;

            var palettesFile = await palettesTask;
            Palettes = palettesFile?.PaletteSets;

            // 3. Load sprite sheet pixel data via JS interop
            // The PNG sprite sheets need browser-native Image decode.
            // For now, sprite pixel extraction will be handled by JS interop
            // calling loadSpriteSheet() and returning raw pixel data.

            // 4. Build metatile definitions (default table since ROM metatiles not exported)
            Metatiles = MetatileData.CreateDefault();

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
