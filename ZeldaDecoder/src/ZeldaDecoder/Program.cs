using System.CommandLine;
using ZeldaDecoder.Export;
using ZeldaDecoder.Palettes;
using ZeldaDecoder.Rom;
using ZeldaDecoder.Dungeons;
using ZeldaDecoder.Overworld;
using ZeldaDecoder.Tiles;

var romPathArg = new Argument<FileInfo>("rom-path")
{
    Description = "Path to zelda.nes ROM file"
};

var outputOption = new Option<DirectoryInfo>("--output", "-o")
{
    Description = "Output directory for extracted data",
    DefaultValueFactory = (_) => new DirectoryInfo("./output")
};

var scaleOption = new Option<int>("--scale", "-s")
{
    Description = "Scale factor for exported PNGs (1, 2, 4)",
    DefaultValueFactory = (_) => 1
};

var alphaColorOption = new Option<string?>("--alpha-color")
{
    Description = "Background color for palette index 0 (e.g., #FF00FF). Default: transparent."
};

var rootCommand = new RootCommand("ZeldaDecoder - Extract game data from The Legend of Zelda NES ROM");

var tilesCommand = new Command("tiles", "Extract tile pattern data");
tilesCommand.Add(romPathArg);
tilesCommand.Add(outputOption);
tilesCommand.Add(scaleOption);
tilesCommand.Add(alphaColorOption);
tilesCommand.SetAction((parseResult) =>
{
    var romPath = parseResult.GetValue(romPathArg)!;
    var output = parseResult.GetValue(outputOption)!;
    var scale = parseResult.GetValue(scaleOption);
    var alphaColor = parseResult.GetValue(alphaColorOption);
    ValidateRom(romPath);

    Console.WriteLine("Reading ROM...");
    var rom = RomReader.Read(romPath.FullName);

    Console.WriteLine("Extracting tiles...");
    var tables = TileDecoder.ExtractAllTables(rom);
    Console.WriteLine($"Found {tables.Count} pattern tables.");

    Console.WriteLine("Extracting palettes...");
    var palettes = PaletteExtractor.ExtractPalettes(rom);
    Console.WriteLine($"Found {palettes.Count} palette sets.");

    OutputManager.EnsureDirectories(output.FullName);

    Console.WriteLine("Exporting sprite sheets...");
    SpriteSheetExporter.ExportNamedSheets(rom, tables, palettes, output.FullName, scale);

    Console.WriteLine($"Tile extraction complete. Output: {output.FullName}/graphics/");
});

var overworldCommand = new Command("overworld", "Extract overworld map data");
overworldCommand.Add(romPathArg);
overworldCommand.Add(outputOption);
overworldCommand.Add(scaleOption);
overworldCommand.SetAction((parseResult) =>
{
    var romPath = parseResult.GetValue(romPathArg)!;
    var output = parseResult.GetValue(outputOption)!;
    var scale = parseResult.GetValue(scaleOption);
    ValidateRom(romPath);

    Console.WriteLine("Reading ROM...");
    var rom = RomReader.Read(romPath.FullName);

    Console.WriteLine("Decoding overworld map...");
    var overworldMap = OverworldDecoder.DecodeOverworld(rom);
    Console.WriteLine($"Decoded {overworldMap.Screens.Length} screens with {overworldMap.ColumnDefinitions.Length} column definitions.");

    OutputManager.EnsureDirectories(output.FullName);

    Console.WriteLine("Exporting screens.json...");
    OverworldMapExporter.ExportScreensJson(overworldMap,
        OutputManager.GetPath(output.FullName, "overworld", "screens.json"));

    Console.WriteLine("Generating composite overworld map...");
    var tables = TileDecoder.ExtractAllTables(rom);
    var palettes = PaletteExtractor.ExtractPalettes(rom);
    OverworldMapExporter.ExportCompositeMap(overworldMap, tables, palettes,
        OutputManager.GetPath(output.FullName, "overworld", "overworld-map.png"), scale);

    Console.WriteLine($"Overworld extraction complete. Output: {output.FullName}/overworld/");
});

var dungeonsCommand = new Command("dungeons", "Extract dungeon room data");
dungeonsCommand.Add(romPathArg);
dungeonsCommand.Add(outputOption);
dungeonsCommand.Add(scaleOption);
dungeonsCommand.SetAction((parseResult) =>
{
    var romPath = parseResult.GetValue(romPathArg)!;
    var output = parseResult.GetValue(outputOption)!;
    var scale = parseResult.GetValue(scaleOption);
    ValidateRom(romPath);

    Console.WriteLine("Reading ROM...");
    var rom = RomReader.Read(romPath.FullName);

    Console.WriteLine("Decoding dungeon rooms...");
    var dungeonData = DungeonDecoder.DecodeDungeons(rom);
    Console.WriteLine($"Decoded {dungeonData.RoomTemplates.Length} room templates.");

    OutputManager.EnsureDirectories(output.FullName);

    Console.WriteLine("Exporting dungeon JSON...");
    DungeonExporter.ExportDungeonJson(dungeonData,
        OutputManager.GetPath(output.FullName, "dungeons", ""));

    Console.WriteLine("Generating room previews...");
    var tables = TileDecoder.ExtractAllTables(rom);
    var palettes = PaletteExtractor.ExtractPalettes(rom);
    DungeonExporter.ExportRoomPreviews(dungeonData, tables, palettes,
        OutputManager.GetPath(output.FullName, "dungeons", ""), scale);

    Console.WriteLine($"Dungeon extraction complete. Output: {output.FullName}/dungeons/");
});

var allCommand = new Command("all", "Extract all game data");
allCommand.Add(romPathArg);
allCommand.Add(outputOption);
allCommand.SetAction((parseResult) =>
{
    var romPath = parseResult.GetValue(romPathArg)!;
    ValidateRom(romPath);
    Console.WriteLine("Full extraction not implemented yet.");
});

rootCommand.Add(tilesCommand);
rootCommand.Add(overworldCommand);
rootCommand.Add(dungeonsCommand);
rootCommand.Add(allCommand);

return rootCommand.Parse(args).Invoke();

static void ValidateRom(FileInfo romFile)
{
    if (!romFile.Exists)
    {
        Console.Error.WriteLine($"Error: ROM file not found: {romFile.FullName}");
        Environment.Exit(1);
    }

    using var stream = romFile.OpenRead();
    var magic = new byte[4];
    if (stream.Read(magic, 0, 4) < 4 ||
        magic[0] != 0x4E || magic[1] != 0x45 || magic[2] != 0x53 || magic[3] != 0x1A)
    {
        Console.Error.WriteLine($"Error: {romFile.Name} is not a valid iNES ROM file.");
        Environment.Exit(1);
    }

    Console.WriteLine($"ROM validated: {romFile.Name}");
}
