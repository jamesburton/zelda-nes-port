using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZeldaDecoder.Export;

/// <summary>
/// Centralized JSON serialization with consistent formatting.
/// </summary>
public static class JsonExporter
{
    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>
    /// Exports data as formatted JSON to the specified path.
    /// Ensures the directory exists before writing.
    /// </summary>
    public static void Export<T>(T data, string outputPath)
    {
        var dir = Path.GetDirectoryName(outputPath);
        if (dir != null) Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(data, DefaultOptions);
        File.WriteAllText(outputPath, json);
    }
}
