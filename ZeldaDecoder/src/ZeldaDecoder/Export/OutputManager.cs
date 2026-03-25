namespace ZeldaDecoder.Export;

/// <summary>
/// Manages the output directory structure for exported game data.
/// </summary>
public static class OutputManager
{
    private static readonly string[] Subdirectories =
    [
        "graphics",
        "overworld",
        "dungeons",
        "enemies",
        "items",
        "audio"
    ];

    /// <summary>
    /// Ensures all required output subdirectories exist under the given root.
    /// </summary>
    public static void EnsureDirectories(string outputRoot)
    {
        Directory.CreateDirectory(outputRoot);
        foreach (var subdir in Subdirectories)
        {
            Directory.CreateDirectory(Path.Combine(outputRoot, subdir));
        }
    }

    /// <summary>
    /// Returns the full path for a file within a given category subdirectory.
    /// </summary>
    public static string GetPath(string outputRoot, string category, string filename)
    {
        return Path.Combine(outputRoot, category, filename);
    }
}
