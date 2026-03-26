using FluentAssertions;
using ZeldaGame.Data;
using ZeldaGame.Game.Caves;
using ZeldaGame.Game.Items;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.World;

public class SecondQuestTests
{
    // --- Quest data loading ---

    [Fact]
    public void SecondQuest_DefaultQuestNumberIs1()
    {
        var quest = new SecondQuest();
        quest.QuestNumber.Should().Be(1);
        quest.IsSecondQuest.Should().BeFalse();
    }

    [Fact]
    public void SecondQuest_CanSwitchToQuest2()
    {
        var quest = new SecondQuest();
        quest.TriggerSecondQuest();

        quest.QuestNumber.Should().Be(2);
        quest.IsSecondQuest.Should().BeTrue();
    }

    [Fact]
    public void SecondQuest_LoadQuestData_SetsQuestData()
    {
        var quest = new SecondQuest();
        var questFile = new QuestFile
        {
            Dungeons = new[]
            {
                new DungeonEntry { DungeonNumber = 1, Rooms = Array.Empty<RoomEntry>() }
            }
        };

        quest.LoadQuestData(1, questFile);

        quest.GetDungeonEntrance(1).Should().NotBeNull();
    }

    [Fact]
    public void SecondQuest_DungeonEntrances_DifferBetweenQuests()
    {
        var quest = new SecondQuest();

        var q1 = new QuestFile
        {
            Dungeons = new[]
            {
                new DungeonEntry
                {
                    DungeonNumber = 1,
                    Rooms = new[] { new RoomEntry { Position = 0x37 } }
                }
            }
        };
        var q2 = new QuestFile
        {
            Dungeons = new[]
            {
                new DungeonEntry
                {
                    DungeonNumber = 1,
                    Rooms = new[] { new RoomEntry { Position = 0x73 } }
                }
            }
        };

        quest.LoadQuestData(1, q1);
        quest.LoadQuestData(2, q2);

        // Quest 1 entrance
        quest.QuestNumber = 1;
        var entrance1 = quest.GetDungeonEntrance(1);
        entrance1.Should().NotBeNull();

        // Quest 2 entrance
        quest.QuestNumber = 2;
        var entrance2 = quest.GetDungeonEntrance(1);
        entrance2.Should().NotBeNull();

        // They should differ
        entrance1!.Rooms[0].Position.Should().NotBe(entrance2!.Rooms[0].Position);
    }

    // --- Name "ZELDA" triggers Quest 2 ---

    [Fact]
    public void SecondQuest_ZeldaName_TriggersQuest2()
    {
        var quest = new SecondQuest();

        quest.CheckNameTrigger("ZELDA").Should().BeTrue();
        quest.QuestNumber.Should().Be(2);
    }

    [Fact]
    public void SecondQuest_OtherName_DoesNotTrigger()
    {
        var quest = new SecondQuest();

        quest.CheckNameTrigger("LINK").Should().BeFalse();
        quest.QuestNumber.Should().Be(1);
    }

    // --- Shop interaction ---

    [Fact]
    public void ShopInteraction_CanBuyItemWithSufficientRupees()
    {
        var shop = new ShopInteraction();
        shop.SetItems(new[]
        {
            new ShopItem { ItemId = ItemId.BlueCandle, Price = 60 },
            new ShopItem { ItemId = ItemId.Key, Price = 80 },
            new ShopItem { ItemId = ItemId.BlueRing, Price = 250 }
        });

        var inventory = new Inventory { RupeeCount = 100 };

        var result = shop.TryPurchase(0, inventory);
        result.Should().BeTrue();
        inventory.RupeeCount.Should().Be(40); // 100 - 60
        inventory.HasBlueCandle.Should().BeTrue();
    }

    [Fact]
    public void ShopInteraction_CannotBuyWithInsufficientRupees()
    {
        var shop = new ShopInteraction();
        shop.SetItems(new[]
        {
            new ShopItem { ItemId = ItemId.BlueRing, Price = 250 }
        });

        var inventory = new Inventory { RupeeCount = 100 };

        var result = shop.TryPurchase(0, inventory);
        result.Should().BeFalse();
        inventory.RupeeCount.Should().Be(100); // Unchanged
    }

    [Fact]
    public void ShopInteraction_ItemRemovedAfterPurchase()
    {
        var shop = new ShopInteraction();
        shop.SetItems(new[]
        {
            new ShopItem { ItemId = ItemId.BlueCandle, Price = 60 }
        });

        var inventory = new Inventory { RupeeCount = 100 };
        shop.TryPurchase(0, inventory);

        // Cannot buy same item again
        shop.TryPurchase(0, inventory).Should().BeFalse();
    }
}

public class CaveRendererTests
{
    [Fact]
    public void CaveRenderer_CanCreateWithCaveData()
    {
        var cave = new CaveData
        {
            CaveType = CaveType.ItemCave,
            NpcText = "IT'S DANGEROUS TO GO ALONE! TAKE THIS.",
            Items = new[] { new CaveItem { ItemId = ItemId.WoodenSword } }
        };

        var renderer = new CaveRenderer();
        renderer.LoadCave(cave);

        renderer.CurrentCave.Should().NotBeNull();
        renderer.CurrentCave!.CaveType.Should().Be(CaveType.ItemCave);
    }
}
