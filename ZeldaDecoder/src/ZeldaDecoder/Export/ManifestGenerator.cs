using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZeldaDecoder.Export;

/// <summary>
/// Generates manifest.json cataloging all exported files with metadata.
/// </summary>
public static class ManifestGenerator
{
    /// <summary>
    /// Scans the output directory and generates manifest.json with file listings and metadata.
    /// </summary>
    public static void GenerateManifest(string outputRoot, DecoderResults results)
    {
        var files = new List<object>();

        // Scan output directory for all exported files
        if (Directory.Exists(outputRoot))
        {
            foreach (var filePath in Directory.GetFiles(outputRoot, "*.*", SearchOption.AllDirectories))
            {
                var relativePath = Path.GetRelativePath(outputRoot, filePath).Replace('\\', '/');
                if (relativePath == "manifest.json") continue; // Don't include self

                var ext = Path.GetExtension(filePath).ToLowerInvariant();
                var type = ext switch
                {
                    ".png" => "png",
                    ".json" => "json",
                    _ => "other"
                };

                var domain = DetermineFileDomain(relativePath);
                var metadata = GetFileMetadata(relativePath, domain, results);

                files.Add(new
                {
                    path = relativePath,
                    type,
                    domain,
                    size = new FileInfo(filePath).Length,
                    metadata
                });
            }
        }

        var manifest = new
        {
            version = "1.0.0",
            romFile = results.RomFile,
            generatedAt = DateTime.UtcNow.ToString("O"),
            files
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() }
        };

        var json = JsonSerializer.Serialize(manifest, options);
        File.WriteAllText(Path.Combine(outputRoot, "manifest.json"), json);
    }

    private static string DetermineFileDomain(string relativePath)
    {
        var parts = relativePath.Split('/');
        if (parts.Length < 2) return "root";

        return parts[0] switch
        {
            "graphics" => "graphics",
            "overworld" => "overworld",
            "dungeons" => "dungeons",
            "enemies" => "enemies",
            "items" => "items",
            "audio" => "audio",
            _ => "other"
        };
    }

    private static object? GetFileMetadata(string relativePath, string domain, DecoderResults results)
    {
        return domain switch
        {
            "graphics" => new
            {
                tileCount = results.PatternTableCount * 256,
                patternTableCount = results.PatternTableCount,
                paletteSetCount = results.PaletteSetCount
            },
            "overworld" => new
            {
                screenCount = results.OverworldScreenCount
            },
            "dungeons" => (object)new
            {
                roomTemplateCount = results.RoomTemplateCount
            },
            "enemies" => new
            {
                enemyTypeCount = results.EnemyTypeCount,
                placementCount = results.EnemyPlacementCount
            },
            "items" => new
            {
                shopCount = results.ShopCount,
                caveCount = results.CaveCount,
                dungeonItemCount = results.DungeonItemCount
            },
            "audio" => new
            {
                trackCount = results.MusicTrackCount,
                soundEffectCount = results.SoundEffectCount
            },
            _ => null
        };
    }
}

/// <summary>
/// Aggregated counts from all decoders for manifest metadata.
/// </summary>
public record DecoderResults
{
    public int PatternTableCount { get; init; }
    public int PaletteSetCount { get; init; }
    public int OverworldScreenCount { get; init; }
    public int RoomTemplateCount { get; init; }
    public int EnemyTypeCount { get; init; }
    public int EnemyPlacementCount { get; init; }
    public int ShopCount { get; init; }
    public int CaveCount { get; init; }
    public int DungeonItemCount { get; init; }
    public int MusicTrackCount { get; init; }
    public int SoundEffectCount { get; init; }
    public string RomFile { get; init; } = "";
}
