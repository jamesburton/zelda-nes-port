namespace ZeldaDecoder.Export;

/// <summary>
/// Stub for TDD RED phase.
/// </summary>
public static class ManifestGenerator
{
    public static void GenerateManifest(string outputRoot, DecoderResults results)
    {
        throw new NotImplementedException();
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
