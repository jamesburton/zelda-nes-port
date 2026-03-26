using System.Text.Json;
using System.Text.Json.Serialization;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using ZeldaDecoder.Palettes;
using ZeldaDecoder.Tiles;

namespace ZeldaDecoder.Dungeons;

/// <summary>
/// Exports dungeon data as JSON and room preview PNGs.
/// </summary>
public static class DungeonExporter
{
    private const int RoomColumns = 12;
    private const int RoomRows = 7;
    private const int MetatilePixelSize = 16;

    public static void ExportDungeonJson(DungeonData data, string outputPath)
    {
        Directory.CreateDirectory(outputPath);

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() }
        };

        // Export quest1.json
        ExportQuestFile(data.Quest1Dungeons, data.RoomTemplates,
            Path.Combine(outputPath, "quest1.json"), options);

        // Export quest2.json
        ExportQuestFile(data.Quest2Dungeons, data.RoomTemplates,
            Path.Combine(outputPath, "quest2.json"), options);
    }

    private static void ExportQuestFile(DungeonLayout[] dungeons, RoomLayout[] roomTemplates,
        string filePath, JsonSerializerOptions options)
    {
        var dungeonList = new List<object>();

        foreach (var dungeon in dungeons)
        {
            var roomList = new List<object>();
            foreach (var (position, templateId) in dungeon.RoomPositionToTemplate)
            {
                var room = templateId < roomTemplates.Length ? roomTemplates[templateId] : null;
                roomList.Add(new
                {
                    position,
                    templateId,
                    metatiles = room != null ? FlattenMetatiles(room.Metatiles) : null,
                    doorStates = room?.DoorStates
                });
            }

            dungeonList.Add(new
            {
                dungeonNumber = dungeon.DungeonNumber,
                rooms = roomList
            });
        }

        var output = new { dungeons = dungeonList };
        File.WriteAllText(filePath, JsonSerializer.Serialize(output, options));
    }

    /// <summary>
    /// Flattens a 2D metatile grid (12 cols x 7 rows) into a column-major int array of 84 elements.
    /// </summary>
    private static int[] FlattenMetatiles(int[,] grid)
    {
        var flat = new int[RoomColumns * RoomRows];
        for (int c = 0; c < RoomColumns; c++)
        {
            for (int r = 0; r < RoomRows; r++)
            {
                flat[c * RoomRows + r] = grid[c, r];
            }
        }
        return flat;
    }

    public static void ExportRoomPreviews(DungeonData data, List<PatternTable> tables,
        List<PaletteSet> palettes, string outputPath, int scale = 1)
    {
        Directory.CreateDirectory(outputPath);

        var palette = palettes.FirstOrDefault(p => p.Context == PaletteContext.Dungeon)
                      ?? palettes[0];

        foreach (var room in data.RoomTemplates)
        {
            int width = RoomColumns * MetatilePixelSize * scale;
            int height = RoomRows * MetatilePixelSize * scale;

            using var image = new Image<Rgba32>(width, height);

            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < accessor.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    row.Fill(new Rgba32(0, 0, 0, 255));
                }
            });

            // Render each metatile as a colored block
            for (int c = 0; c < RoomColumns; c++)
            {
                for (int r = 0; r < RoomRows; r++)
                {
                    int metatileId = room.Metatiles[c, r];
                    int px = c * MetatilePixelSize * scale;
                    int py = r * MetatilePixelSize * scale;

                    // Map metatile ID to a color
                    int palIdx = (metatileId / 16) % 4;
                    int colIdx = (metatileId % 3) + 1;
                    var nesColor = palette.GetRgbColor(palIdx, colIdx);
                    var pixel = new Rgba32(nesColor.R, nesColor.G, nesColor.B, 255);

                    int blockW = MetatilePixelSize * scale;
                    int blockH = MetatilePixelSize * scale;

                    image.ProcessPixelRows(accessor =>
                    {
                        for (int dy = 0; dy < blockH && py + dy < accessor.Height; dy++)
                        {
                            var rowSpan = accessor.GetRowSpan(py + dy);
                            for (int dx = 0; dx < blockW && px + dx < rowSpan.Length; dx++)
                            {
                                rowSpan[px + dx] = pixel;
                            }
                        }
                    });
                }
            }

            string filename = $"room-{room.RoomTemplateId:D3}.png";
            image.SaveAsPng(Path.Combine(outputPath, filename));
        }
    }
}
