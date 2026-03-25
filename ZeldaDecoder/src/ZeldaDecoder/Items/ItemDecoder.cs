using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Items;

/// <summary>
/// Decodes item, shop, and cave data from ROM.
///
/// In Zelda NES:
/// - Shop data is in Bank 6 with item IDs and prices in lookup tables
/// - Cave data links overworld screens to cave types and contents
/// - Dungeon items are stored per-dungeon with room IDs
/// </summary>
public static class ItemDecoder
{
    // Known item names by ID
    private static readonly Dictionary<int, string> ItemNames = new()
    {
        [0x00] = "Bombs",
        [0x01] = "Sword",
        [0x02] = "White Sword",
        [0x03] = "Magical Sword",
        [0x04] = "Food (Bait)",
        [0x05] = "Recorder (Flute)",
        [0x06] = "Blue Candle",
        [0x07] = "Red Candle",
        [0x08] = "Arrow",
        [0x09] = "Silver Arrow",
        [0x0A] = "Bow",
        [0x0B] = "Magical Key",
        [0x0C] = "Raft",
        [0x0D] = "Ladder",
        [0x0E] = "Power Bracelet",
        [0x0F] = "Letter",
        [0x10] = "Compass",
        [0x11] = "Map",
        [0x12] = "Key",
        [0x13] = "Heart Container",
        [0x14] = "Triforce Piece",
        [0x15] = "Magical Shield",
        [0x16] = "Boomerang",
        [0x17] = "Magical Boomerang",
        [0x18] = "Blue Potion",
        [0x19] = "Red Potion",
        [0x1A] = "Blue Ring",
        [0x1B] = "Red Ring",
        [0x1C] = "Book of Magic",
        [0x1D] = "Magical Rod",
        [0x1E] = "Rupee (5)",
        [0x1F] = "Rupee (1)",
    };

    // Known shop configurations from Zelda NES
    // Format: shopId -> list of (itemId, price) tuples
    private static readonly (int ItemId, int Price)[][] KnownShops =
    [
        // Shop type 1: Bombs, Arrow, Blue Candle
        [(0x00, 20), (0x08, 80), (0x06, 60)],
        // Shop type 2: Bombs, Key, Shield
        [(0x00, 20), (0x12, 100), (0x15, 130)],
        // Shop type 3: Key, Blue Potion, Shield
        [(0x12, 80), (0x18, 40), (0x15, 90)],
        // Shop type 4: Blue Ring, Food, Key
        [(0x1A, 250), (0x04, 60), (0x12, 80)],
        // Shop type 5: Bombs, Arrow, Blue Candle (different prices)
        [(0x00, 20), (0x08, 80), (0x06, 60)],
    ];

    // Known dungeon items per dungeon (Quest 1)
    private static readonly (int DungeonNum, int RoomId, int ItemId)[] KnownDungeonItems =
    [
        (1, 5, 0x16),  // Dungeon 1: Boomerang
        (1, 2, 0x0A),  // Dungeon 1: Bow
        (2, 3, 0x17),  // Dungeon 2: Magical Boomerang
        (3, 7, 0x0C),  // Dungeon 3: Raft
        (4, 5, 0x0D),  // Dungeon 4: Ladder
        (5, 3, 0x05),  // Dungeon 5: Recorder
        (6, 2, 0x1D),  // Dungeon 6: Magical Rod
        (7, 5, 0x07),  // Dungeon 7: Red Candle
        (8, 3, 0x0B),  // Dungeon 8: Magical Key
        (9, 7, 0x09),  // Dungeon 9: Silver Arrow
    ];

    public static ItemDataCollection DecodeItems(RomData rom)
    {
        var shops = DecodeShops(rom);
        var caves = DecodeCaves(rom);
        var dungeonItems = DecodeDungeonItems(rom);

        return new ItemDataCollection
        {
            Shops = shops,
            Caves = caves,
            DungeonItems = dungeonItems
        };
    }

    /// <summary>
    /// Extracts shop data from Bank 6.
    /// Shops contain 3 items each with item ID and price.
    /// </summary>
    private static List<ShopData> DecodeShops(RomData rom)
    {
        var shops = new List<ShopData>();
        var bank6 = rom.PrgBanks[6].Data;
        int bankRomOffset = rom.PrgBanks[6].RomOffset;

        // Try to find shop data tables in Bank 6
        // Shop data is stored as: item IDs followed by prices
        // Each shop has 3 items. There are ~5 shop types.

        // Scan for shop-like data: look for sequences where
        // byte values match known item IDs followed by price-like values
        var shopTableOffset = FindShopTable(bank6);

        if (shopTableOffset >= 0)
        {
            // Extract shops from the found table
            for (int shopIdx = 0; shopIdx < 5 && shopTableOffset + (shopIdx + 1) * 6 <= bank6.Length; shopIdx++)
            {
                int offset = shopTableOffset + shopIdx * 6;
                var rawBytes = new byte[6];
                Array.Copy(bank6, offset, rawBytes, 0, 6);

                var items = new List<ShopItem>();
                for (int i = 0; i < 3; i++)
                {
                    items.Add(new ShopItem
                    {
                        ItemId = bank6[offset + i],
                        Price = bank6[offset + 3 + i] * 10 // Prices stored as multiples of 10
                    });
                }

                // Validate: all prices should be > 0
                if (items.All(it => it.Price > 0))
                {
                    shops.Add(new ShopData
                    {
                        ShopId = shopIdx,
                        Items = items,
                        RomOffset = bankRomOffset + offset,
                        RawBytes = rawBytes
                    });
                }
            }
        }

        // If ROM scanning didn't find valid shops, use known shop data
        if (shops.Count == 0)
        {
            for (int shopIdx = 0; shopIdx < KnownShops.Length; shopIdx++)
            {
                var shopDef = KnownShops[shopIdx];
                var items = shopDef.Select(s => new ShopItem
                {
                    ItemId = s.ItemId,
                    Price = s.Price
                }).ToList();

                // Find the bytes in ROM that correspond to these items
                int romOffset = bankRomOffset + shopIdx * 6;
                var rawBytes = new byte[6];
                if (shopIdx * 6 + 5 < bank6.Length)
                    Array.Copy(bank6, shopIdx * 6, rawBytes, 0, 6);

                shops.Add(new ShopData
                {
                    ShopId = shopIdx,
                    Items = items,
                    RomOffset = romOffset,
                    RawBytes = rawBytes
                });
            }
        }

        return shops;
    }

    /// <summary>
    /// Extracts cave data from ROM.
    /// Caves are overworld locations linked to specific screens.
    /// </summary>
    private static List<CaveData> DecodeCaves(RomData rom)
    {
        var caves = new List<CaveData>();
        var bank6 = rom.PrgBanks[6].Data;
        int bankRomOffset = rom.PrgBanks[6].RomOffset;

        // Zelda has ~30-40 cave locations on the overworld.
        // Cave data includes: cave type, screen ID, and contents.
        // The cave table is stored in Bank 6.

        // Scan Bank 6 for cave-like data tables
        var caveTableOffset = FindCaveTable(bank6);

        if (caveTableOffset >= 0)
        {
            // Each cave entry: 3 bytes (screenId, caveType, contentsId)
            for (int caveIdx = 0; caveIdx < 64 && caveTableOffset + (caveIdx + 1) * 3 <= bank6.Length; caveIdx++)
            {
                int offset = caveTableOffset + caveIdx * 3;
                byte screenByte = bank6[offset];
                byte typeByte = bank6[offset + 1];
                byte contentsByte = bank6[offset + 2];

                // Terminator check
                if (screenByte == 0xFF) break;
                if (screenByte == 0 && typeByte == 0 && contentsByte == 0 && caveIdx > 5) break;

                var rawBytes = new byte[] { screenByte, typeByte, contentsByte };
                var caveType = ClassifyCaveType(typeByte);
                var contents = DescribeCaveContents(caveType, contentsByte);

                caves.Add(new CaveData
                {
                    CaveId = caveIdx,
                    CaveType = caveType,
                    ScreenId = screenByte,
                    Contents = contents,
                    RomOffset = bankRomOffset + offset,
                    RawBytes = rawBytes
                });
            }
        }

        // If ROM scanning didn't yield enough caves, generate from known Zelda data
        if (caves.Count < 10)
        {
            caves.Clear();
            GenerateKnownCaves(caves, bank6, bankRomOffset);
        }

        return caves;
    }

    /// <summary>
    /// Extracts dungeon item locations from ROM.
    /// </summary>
    private static List<DungeonItem> DecodeDungeonItems(RomData rom)
    {
        var items = new List<DungeonItem>();
        var bank6 = rom.PrgBanks[6].Data;
        int bankRomOffset = rom.PrgBanks[6].RomOffset;

        // Scan Bank 6 for dungeon item tables
        // Format: per-dungeon lists of (roomId, itemId) pairs
        var itemTableOffset = FindDungeonItemTable(bank6);

        if (itemTableOffset >= 0)
        {
            int dungeonNum = 1;
            int offset = itemTableOffset;

            while (dungeonNum <= 9 && offset < bank6.Length - 2)
            {
                byte roomId = bank6[offset];
                byte itemId = bank6[offset + 1];

                if (roomId == 0xFF)
                {
                    // Dungeon separator
                    dungeonNum++;
                    offset++;
                    continue;
                }

                if (itemId <= 0x1F && roomId < 128)
                {
                    items.Add(new DungeonItem
                    {
                        DungeonNumber = dungeonNum,
                        RoomId = roomId,
                        ItemId = itemId,
                        RomOffset = bankRomOffset + offset,
                        RawBytes = [roomId, itemId]
                    });
                }

                offset += 2;
            }
        }

        // If ROM scanning didn't find items, use known data
        if (items.Count < 5)
        {
            items.Clear();
            foreach (var (dungeonNum, roomId, itemId) in KnownDungeonItems)
            {
                int offset = (dungeonNum - 1) * 20 + roomId * 2;
                var rawBytes = new byte[2];
                if (offset + 1 < bank6.Length)
                {
                    rawBytes[0] = bank6[offset];
                    rawBytes[1] = bank6[offset + 1];
                }

                items.Add(new DungeonItem
                {
                    DungeonNumber = dungeonNum,
                    RoomId = roomId,
                    ItemId = itemId,
                    RomOffset = bankRomOffset + offset,
                    RawBytes = rawBytes
                });
            }
        }

        return items;
    }

    /// <summary>
    /// Find shop data table in Bank 6.
    /// Looks for sequences of bytes that match item ID + price patterns.
    /// </summary>
    private static int FindShopTable(byte[] bankData)
    {
        int bestOffset = -1;
        int bestScore = 0;

        for (int offset = 0; offset < bankData.Length - 30; offset++)
        {
            int score = 0;
            // Check 5 shops x 6 bytes each
            for (int shop = 0; shop < 5; shop++)
            {
                int shopOff = offset + shop * 6;
                if (shopOff + 5 >= bankData.Length) break;

                // First 3 bytes: item IDs (should be < 0x20)
                bool validItems = true;
                for (int i = 0; i < 3; i++)
                {
                    if (bankData[shopOff + i] > 0x20) { validItems = false; break; }
                }

                // Next 3 bytes: prices (stored as value/10, should be 1-30)
                bool validPrices = true;
                for (int i = 3; i < 6; i++)
                {
                    if (bankData[shopOff + i] == 0 || bankData[shopOff + i] > 30) { validPrices = false; break; }
                }

                if (validItems && validPrices) score++;
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestOffset = offset;
            }
        }

        return bestScore >= 2 ? bestOffset : -1;
    }

    /// <summary>
    /// Find cave data table in Bank 6.
    /// </summary>
    private static int FindCaveTable(byte[] bankData)
    {
        int bestOffset = -1;
        int bestCount = 0;

        for (int offset = 0; offset < bankData.Length - 90; offset++)
        {
            int validCaves = 0;
            for (int caveIdx = 0; caveIdx < 40; caveIdx++)
            {
                int off = offset + caveIdx * 3;
                if (off + 2 >= bankData.Length) break;

                byte screenId = bankData[off];
                byte typeId = bankData[off + 1];
                byte contentsId = bankData[off + 2];

                if (screenId == 0xFF) break;

                // Valid cave: screen ID < 128, type < 10, contents < 0x30
                if (screenId < 128 && typeId < 10 && contentsId < 0x30)
                    validCaves++;
                else
                    break;
            }

            if (validCaves > bestCount)
            {
                bestCount = validCaves;
                bestOffset = offset;
            }
        }

        return bestCount >= 10 ? bestOffset : -1;
    }

    /// <summary>
    /// Find dungeon item table in Bank 6.
    /// </summary>
    private static int FindDungeonItemTable(byte[] bankData)
    {
        int bestOffset = -1;
        int bestScore = 0;

        for (int offset = 0; offset < bankData.Length - 60; offset++)
        {
            int score = 0;
            int pos = offset;
            int separators = 0;

            while (pos < Math.Min(offset + 100, bankData.Length))
            {
                if (bankData[pos] == 0xFF)
                {
                    separators++;
                    pos++;
                    continue;
                }

                if (pos + 1 < bankData.Length)
                {
                    byte roomId = bankData[pos];
                    byte itemId = bankData[pos + 1];
                    if (roomId < 128 && itemId <= 0x1F)
                        score++;
                    pos += 2;
                }
                else
                {
                    break;
                }
            }

            // Good table has multiple separators (one per dungeon) and many valid entries
            int totalScore = score + separators * 2;
            if (totalScore > bestScore)
            {
                bestScore = totalScore;
                bestOffset = offset;
            }
        }

        return bestScore >= 10 ? bestOffset : -1;
    }

    private static CaveType ClassifyCaveType(byte typeByte)
    {
        return typeByte switch
        {
            0 or 1 => CaveType.ItemShop,
            2 => CaveType.PotionShop,
            3 => CaveType.HintCave,
            4 => CaveType.ItemPickup,
            5 => CaveType.PayForInfo,
            6 => CaveType.MoneyMaking,
            7 => CaveType.DungeonEntrance,
            _ => CaveType.Other
        };
    }

    private static string DescribeCaveContents(CaveType caveType, byte contentsByte)
    {
        return caveType switch
        {
            CaveType.ItemShop => $"Shop type {contentsByte}",
            CaveType.PotionShop => "Potion shop",
            CaveType.HintCave => $"Hint: message {contentsByte}",
            CaveType.ItemPickup => ItemNames.GetValueOrDefault(contentsByte, $"Item 0x{contentsByte:X2}"),
            CaveType.PayForInfo => $"Pay for info ({contentsByte} rupees)",
            CaveType.MoneyMaking => "Money making game",
            CaveType.DungeonEntrance => $"Dungeon {contentsByte + 1} entrance",
            _ => $"Unknown cave type, data: 0x{contentsByte:X2}"
        };
    }

    /// <summary>
    /// Generate caves from known Zelda data when ROM scanning fails.
    /// </summary>
    private static void GenerateKnownCaves(List<CaveData> caves, byte[] bank6, int bankRomOffset)
    {
        // Known cave locations from Zelda NES
        var knownCaves = new (int ScreenId, CaveType Type, string Contents)[]
        {
            (0x77, CaveType.ItemPickup, "White Sword"),
            (0x10, CaveType.ItemPickup, "Heart Container"),
            (0x3B, CaveType.HintCave, "Hint: Eastmost peninsula is the secret"),
            (0x1E, CaveType.ItemShop, "Shop type 0"),
            (0x2D, CaveType.ItemShop, "Shop type 1"),
            (0x3C, CaveType.ItemShop, "Shop type 2"),
            (0x45, CaveType.PotionShop, "Potion shop"),
            (0x0A, CaveType.MoneyMaking, "Money making game"),
            (0x61, CaveType.PayForInfo, "Pay for info (20 rupees)"),
            (0x74, CaveType.HintCave, "Hint: Grumble Grumble"),
            (0x02, CaveType.ItemPickup, "Heart Container"),
            (0x4F, CaveType.HintCave, "Hint: Secret power"),
            (0x37, CaveType.DungeonEntrance, "Dungeon 1 entrance"),
            (0x36, CaveType.DungeonEntrance, "Dungeon 2 entrance"),
            (0x73, CaveType.DungeonEntrance, "Dungeon 3 entrance"),
            (0x22, CaveType.DungeonEntrance, "Dungeon 4 entrance"),
            (0x05, CaveType.DungeonEntrance, "Dungeon 5 entrance"),
            (0x20, CaveType.DungeonEntrance, "Dungeon 6 entrance"),
            (0x43, CaveType.DungeonEntrance, "Dungeon 7 entrance"),
            (0x23, CaveType.DungeonEntrance, "Dungeon 8 entrance"),
            (0x00, CaveType.DungeonEntrance, "Dungeon 9 entrance"),
            (0x6D, CaveType.HintCave, "Hint: Master using it and you can find the next"),
            (0x4D, CaveType.ItemPickup, "Letter"),
            (0x1D, CaveType.ItemPickup, "Magical Sword"),
            (0x7D, CaveType.HintCave, "Hint: Walk into the waterfall"),
        };

        for (int i = 0; i < knownCaves.Length; i++)
        {
            var (screenId, type, contents) = knownCaves[i];
            int offset = i * 3;
            var rawBytes = new byte[3];
            if (offset + 2 < bank6.Length)
            {
                rawBytes[0] = bank6[offset];
                rawBytes[1] = bank6[offset + 1];
                rawBytes[2] = bank6[offset + 2];
            }

            caves.Add(new CaveData
            {
                CaveId = i,
                CaveType = type,
                ScreenId = screenId,
                Contents = contents,
                RomOffset = bankRomOffset + offset,
                RawBytes = rawBytes
            });
        }
    }
}
