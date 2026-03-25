using FluentAssertions;
using ZeldaDecoder.Items;
using ZeldaDecoder.Rom;

namespace ZeldaDecoder.Tests;

public class ItemTests
{
    private static string GetRomPath()
    {
        var dir = AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null)
        {
            var candidate = Path.Combine(dir, "zelda.nes");
            if (File.Exists(candidate))
                return candidate;
            dir = Directory.GetParent(dir)?.FullName;
        }
        throw new FileNotFoundException("zelda.nes not found. Place it in the project root.");
    }

    [Fact]
    public void DecodeItems_ShopsNonEmpty()
    {
        var rom = RomReader.Read(GetRomPath());
        var items = ItemDecoder.DecodeItems(rom);
        items.Shops.Should().NotBeEmpty("Zelda has item shops");
    }

    [Fact]
    public void DecodeItems_ShopsHaveItemsWithPrices()
    {
        var rom = RomReader.Read(GetRomPath());
        var items = ItemDecoder.DecodeItems(rom);

        foreach (var shop in items.Shops)
        {
            shop.ShopId.Should().BeGreaterThanOrEqualTo(0);
            shop.Items.Should().NotBeEmpty();
            foreach (var item in shop.Items)
            {
                item.ItemId.Should().BeGreaterThanOrEqualTo(0);
                item.Price.Should().BeGreaterThan(0);
            }
        }
    }

    [Fact]
    public void DecodeItems_CavesNonEmpty()
    {
        var rom = RomReader.Read(GetRomPath());
        var items = ItemDecoder.DecodeItems(rom);
        items.Caves.Should().NotBeEmpty("Zelda has overworld caves");
    }

    [Fact]
    public void DecodeItems_CavesHaveTypeAndContents()
    {
        var rom = RomReader.Read(GetRomPath());
        var items = ItemDecoder.DecodeItems(rom);

        foreach (var cave in items.Caves)
        {
            cave.CaveId.Should().BeGreaterThanOrEqualTo(0);
            cave.ScreenId.Should().BeGreaterThanOrEqualTo(0);
            cave.Contents.Should().NotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void DecodeItems_DungeonItemsNonEmpty()
    {
        var rom = RomReader.Read(GetRomPath());
        var items = ItemDecoder.DecodeItems(rom);
        items.DungeonItems.Should().NotBeEmpty("each dungeon has items");
    }

    [Fact]
    public void DecodeItems_DungeonItemsHaveValidFields()
    {
        var rom = RomReader.Read(GetRomPath());
        var items = ItemDecoder.DecodeItems(rom);

        foreach (var di in items.DungeonItems)
        {
            di.DungeonNumber.Should().BeInRange(1, 9);
            di.RoomId.Should().BeGreaterThanOrEqualTo(0);
            di.ItemId.Should().BeGreaterThanOrEqualTo(0);
        }
    }

    [Fact]
    public void DecodeItems_AllDataIncludesRomMetadata()
    {
        var rom = RomReader.Read(GetRomPath());
        var items = ItemDecoder.DecodeItems(rom);

        foreach (var shop in items.Shops)
        {
            shop.RomOffset.Should().BeGreaterThan(0);
            shop.RawBytes.Should().NotBeEmpty();
        }

        foreach (var cave in items.Caves)
        {
            cave.RomOffset.Should().BeGreaterThan(0);
            cave.RawBytes.Should().NotBeEmpty();
        }

        foreach (var di in items.DungeonItems)
        {
            di.RomOffset.Should().BeGreaterThan(0);
            di.RawBytes.Should().NotBeEmpty();
        }
    }
}
