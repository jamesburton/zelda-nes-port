using System.CommandLine;
using ZeldaDecoder.Audio;
using ZeldaDecoder.Dungeons;
using ZeldaDecoder.Enemies;
using ZeldaDecoder.Export;
using ZeldaDecoder.Items;
using ZeldaDecoder.Overworld;
using ZeldaDecoder.Palettes;
using ZeldaDecoder.Rom;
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

var strictOption = new Option<bool>("--strict")
{
    Description = "Fail fast on first decoder error instead of warn-and-continue",
    DefaultValueFactory = (_) => false
};

var verboseOption = new Option<bool>("--verbose", "-v")
{
    Description = "Show detailed step-by-step output",
    DefaultValueFactory = (_) => false
};

var quietOption = new Option<bool>("--quiet", "-q")
{
    Description = "Suppress all output except errors",
    DefaultValueFactory = (_) => false
};

var rootCommand = new RootCommand("ZeldaDecoder - Extract game data from The Legend of Zelda NES ROM");
rootCommand.Add(strictOption);
rootCommand.Add(verboseOption);
rootCommand.Add(quietOption);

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
    var quiet = parseResult.GetValue(quietOption);
    ValidateRom(romPath);

    if (!quiet) Console.WriteLine("Reading ROM...");
    var rom = RomReader.Read(romPath.FullName);

    if (!quiet) Console.WriteLine("Extracting tiles...");
    var tables = TileDecoder.ExtractAllTables(rom);
    if (!quiet) Console.WriteLine($"Found {tables.Count} pattern tables.");

    if (!quiet) Console.WriteLine("Extracting palettes...");
    var palettes = PaletteExtractor.ExtractPalettes(rom);
    if (!quiet) Console.WriteLine($"Found {palettes.Count} palette sets.");

    OutputManager.EnsureDirectories(output.FullName);

    if (!quiet) Console.WriteLine("Exporting sprite sheets...");
    SpriteSheetExporter.ExportNamedSheets(rom, tables, palettes, output.FullName, scale);

    if (!quiet) Console.WriteLine($"Tile extraction complete. Output: {output.FullName}/graphics/");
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
    var quiet = parseResult.GetValue(quietOption);
    ValidateRom(romPath);

    if (!quiet) Console.WriteLine("Reading ROM...");
    var rom = RomReader.Read(romPath.FullName);

    if (!quiet) Console.WriteLine("Decoding overworld map...");
    var overworldMap = OverworldDecoder.DecodeOverworld(rom);
    if (!quiet) Console.WriteLine($"Decoded {overworldMap.Screens.Length} screens with {overworldMap.ColumnDefinitions.Length} column definitions.");

    OutputManager.EnsureDirectories(output.FullName);

    if (!quiet) Console.WriteLine("Exporting screens.json...");
    OverworldMapExporter.ExportScreensJson(overworldMap,
        OutputManager.GetPath(output.FullName, "overworld", "screens.json"));

    if (!quiet) Console.WriteLine("Generating composite overworld map...");
    var tables = TileDecoder.ExtractAllTables(rom);
    var palettes = PaletteExtractor.ExtractPalettes(rom);
    OverworldMapExporter.ExportCompositeMap(overworldMap, tables, palettes,
        OutputManager.GetPath(output.FullName, "overworld", "overworld-map.png"), scale);

    if (!quiet) Console.WriteLine($"Overworld extraction complete. Output: {output.FullName}/overworld/");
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
    var quiet = parseResult.GetValue(quietOption);
    ValidateRom(romPath);

    if (!quiet) Console.WriteLine("Reading ROM...");
    var rom = RomReader.Read(romPath.FullName);

    if (!quiet) Console.WriteLine("Decoding dungeon rooms...");
    var dungeonData = DungeonDecoder.DecodeDungeons(rom);
    if (!quiet) Console.WriteLine($"Decoded {dungeonData.RoomTemplates.Length} room templates.");

    OutputManager.EnsureDirectories(output.FullName);

    if (!quiet) Console.WriteLine("Exporting dungeon JSON...");
    DungeonExporter.ExportDungeonJson(dungeonData,
        OutputManager.GetPath(output.FullName, "dungeons", ""));

    if (!quiet) Console.WriteLine("Generating room previews...");
    var tables = TileDecoder.ExtractAllTables(rom);
    var palettes = PaletteExtractor.ExtractPalettes(rom);
    DungeonExporter.ExportRoomPreviews(dungeonData, tables, palettes,
        OutputManager.GetPath(output.FullName, "dungeons", ""), scale);

    if (!quiet) Console.WriteLine($"Dungeon extraction complete. Output: {output.FullName}/dungeons/");
});

var allCommand = new Command("all", "Extract all game data");
allCommand.Add(romPathArg);
allCommand.Add(outputOption);
allCommand.Add(scaleOption);
allCommand.SetAction((parseResult) =>
{
    var romPath = parseResult.GetValue(romPathArg)!;
    var output = parseResult.GetValue(outputOption)!;
    var scale = parseResult.GetValue(scaleOption);
    var strict = parseResult.GetValue(strictOption);
    var verbose = parseResult.GetValue(verboseOption);
    var quiet = parseResult.GetValue(quietOption);
    ValidateRom(romPath);

    int warnings = 0;
    void Log(string msg)
    {
        if (!quiet) Console.WriteLine(msg);
    }
    void LogVerbose(string msg)
    {
        if (verbose && !quiet) Console.WriteLine($"  [verbose] {msg}");
    }
    void Warn(string msg)
    {
        warnings++;
        if (strict) throw new InvalidOperationException($"[STRICT] {msg}");
        if (!quiet) Console.Error.WriteLine($"  Warning: {msg}");
    }

    try
    {
        // Step 1: Read ROM
        Log("[1/9] Reading ROM...");
        var rom = RomReader.Read(romPath.FullName);
        LogVerbose($"ROM: {rom.Header.PrgRomBanks} PRG banks, mapper {rom.Header.Mapper}");

        // Step 2: Extract tiles
        Log("[2/9] Extracting tile patterns...");
        var tables = TileDecoder.ExtractAllTables(rom);
        LogVerbose($"Found {tables.Count} pattern tables across {tables.Select(t => t.BankIndex).Distinct().Count()} banks");

        // Step 3: Extract palettes
        Log("[3/9] Extracting palettes...");
        var palettes = PaletteExtractor.ExtractPalettes(rom);
        LogVerbose($"Found {palettes.Count} palette sets");

        OutputManager.EnsureDirectories(output.FullName);

        // Step 4: Export sprite sheets
        Log("[4/9] Exporting sprite sheets...");
        try
        {
            SpriteSheetExporter.ExportNamedSheets(rom, tables, palettes, output.FullName, scale);
        }
        catch (Exception ex) when (!strict)
        {
            Warn($"Sprite sheet export issue: {ex.Message}");
        }

        // Export raw tile data as JSON for game engine
        Log("Exporting raw tile data...");
        var tileExportData = tables.Select(t => new
        {
            bankIndex = t.BankIndex,
            tableIndex = t.TableIndex,
            tileCount = t.TileCount,
            tiles = Enumerable.Range(0, t.TileCount).Select(i =>
            {
                var tile = t.GetTile(i);
                var flat = new byte[64];
                for (int r = 0; r < 8; r++)
                    for (int c = 0; c < 8; c++)
                        flat[r * 8 + c] = tile[r, c];
                return flat;
            }).ToArray()
        }).ToList();
        JsonExporter.Export(new { tables = tileExportData },
            OutputManager.GetPath(output.FullName, "graphics", "tiles.json"));

        // Export metatile definitions
        Log("Extracting metatile definitions...");
        var metatileDefs = MetatileExtractor.ExtractOverworldMetatiles(rom);
        LogVerbose($"Extracted {metatileDefs.Count} metatile definitions");
        JsonExporter.Export(new
        {
            metatiles = metatileDefs.Select((m, i) => new
            {
                id = i,
                tl = m.TopLeft,
                tr = m.TopRight,
                bl = m.BottomLeft,
                br = m.BottomRight,
                palette = m.PaletteIndex,
                collision = m.Collision.ToString()
            })
        }, OutputManager.GetPath(output.FullName, "graphics", "metatiles.json"));

        // Step 5: Decode and export overworld
        Log("[5/9] Decoding overworld map...");
        var overworld = OverworldDecoder.DecodeOverworld(rom);
        LogVerbose($"Decoded {overworld.Screens.Length} screens");
        try
        {
            OverworldMapExporter.ExportScreensJson(overworld,
                OutputManager.GetPath(output.FullName, "overworld", "screens.json"));
            OverworldMapExporter.ExportCompositeMap(overworld, tables, palettes,
                OutputManager.GetPath(output.FullName, "overworld", "overworld-map.png"), scale);
        }
        catch (Exception ex) when (!strict)
        {
            Warn($"Overworld export issue: {ex.Message}");
        }

        // Step 6: Decode and export dungeons
        Log("[6/9] Decoding dungeon rooms...");
        var dungeons = DungeonDecoder.DecodeDungeons(rom);
        LogVerbose($"Decoded {dungeons.RoomTemplates.Length} room templates");
        try
        {
            DungeonExporter.ExportDungeonJson(dungeons,
                OutputManager.GetPath(output.FullName, "dungeons", ""));
            DungeonExporter.ExportRoomPreviews(dungeons, tables, palettes,
                OutputManager.GetPath(output.FullName, "dungeons", ""), scale);
        }
        catch (Exception ex) when (!strict)
        {
            Warn($"Dungeon export issue: {ex.Message}");
        }

        // Step 7: Decode and export enemies
        Log("[7/9] Decoding enemy data...");
        var enemyTypes = EnemyDecoder.DecodeEnemyTypes(rom);
        var enemyPlacements = EnemyDecoder.DecodeEnemyPlacements(rom);
        LogVerbose($"Found {enemyTypes.Count} enemy types, {enemyPlacements.Count} placements");
        try
        {
            // Build per-screen enemy data in the format the game engine expects:
            // { screens: [{ screenId, enemies: [{ typeId, x, y, count, rawType }] }] }
            var screenGroups = enemyPlacements
                .GroupBy(p => p.ScreenId)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    screenId = g.Key,
                    enemies = g.Select(p => new
                    {
                        typeId = EnemyDecoder.GetTypeIdString(p.EnemyTypeId),
                        x = p.SpawnX,
                        y = p.SpawnY,
                        count = p.Count,
                        rawType = p.EnemyTypeId
                    }).ToArray()
                }).ToArray();

            JsonExporter.Export(new { screens = screenGroups },
                OutputManager.GetPath(output.FullName, "enemies", "enemies.json"));
            // Keep placements.json for debugging/reference
            JsonExporter.Export(new { placements = enemyPlacements },
                OutputManager.GetPath(output.FullName, "enemies", "placements.json"));
        }
        catch (Exception ex) when (!strict)
        {
            Warn($"Enemy export issue: {ex.Message}");
        }

        // Step 8: Decode and export items/shops/caves
        Log("[8/9] Decoding item and shop data...");
        var items = ItemDecoder.DecodeItems(rom);
        LogVerbose($"Found {items.Shops.Count} shops, {items.Caves.Count} caves, {items.DungeonItems.Count} dungeon items");
        try
        {
            JsonExporter.Export(new { shops = items.Shops, dungeonItems = items.DungeonItems },
                OutputManager.GetPath(output.FullName, "items", "items.json"));
            JsonExporter.Export(new { caves = items.Caves },
                OutputManager.GetPath(output.FullName, "items", "caves.json"));
        }
        catch (Exception ex) when (!strict)
        {
            Warn($"Item export issue: {ex.Message}");
        }

        // Step 9: Decode and export audio
        Log("[9/9] Decoding audio sequences...");
        var audio = AudioDecoder.DecodeAudio(rom);
        LogVerbose($"Found {audio.Tracks.Count} music tracks, {audio.SoundEffects.Count} sound effects");
        try
        {
            JsonExporter.Export(new { tracks = audio.Tracks, soundEffects = audio.SoundEffects },
                OutputManager.GetPath(output.FullName, "audio", "sequences.json"));
        }
        catch (Exception ex) when (!strict)
        {
            Warn($"Audio export issue: {ex.Message}");
        }

        // Export palettes.json
        JsonExporter.Export(new
        {
            palettes = palettes.Select(p => new
            {
                context = p.Context.ToString(),
                romOffset = p.RomOffset,
                palettes = p.Palettes.Select(pal => pal.Select(c => $"0x{c:X2}").ToArray()).ToArray()
            })
        }, OutputManager.GetPath(output.FullName, "graphics", "palettes.json"));

        // Generate manifest
        Log("Generating manifest...");
        var results = new DecoderResults
        {
            PatternTableCount = tables.Count,
            PaletteSetCount = palettes.Count,
            OverworldScreenCount = overworld.Screens.Length,
            RoomTemplateCount = dungeons.RoomTemplates.Length,
            EnemyTypeCount = enemyTypes.Count,
            EnemyPlacementCount = enemyPlacements.Count,
            ShopCount = items.Shops.Count,
            CaveCount = items.Caves.Count,
            DungeonItemCount = items.DungeonItems.Count,
            MusicTrackCount = audio.Tracks.Count,
            SoundEffectCount = audio.SoundEffects.Count,
            RomFile = romPath.Name
        };
        ManifestGenerator.GenerateManifest(output.FullName, results);

        Log("");
        Log($"Extraction complete. Output: {output.FullName}");
        if (warnings > 0)
        {
            Log($"Completed with {warnings} warning(s).");
            Environment.ExitCode = 1;
        }
        else
        {
            Log("All decoders completed successfully.");
            Environment.ExitCode = 0;
        }
    }
    catch (InvalidOperationException ex) when (strict && ex.Message.StartsWith("[STRICT]"))
    {
        Console.Error.WriteLine($"Error (strict mode): {ex.Message}");
        Environment.ExitCode = 2;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Fatal error: {ex.Message}");
        Environment.ExitCode = 2;
    }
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
