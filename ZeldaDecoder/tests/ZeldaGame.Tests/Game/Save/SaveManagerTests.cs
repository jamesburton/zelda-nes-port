using FluentAssertions;
using System.Text.Json;
using ZeldaGame.Game.Save;
using ZeldaGame.Game.Items;

namespace ZeldaGame.Tests.Game.Save;

public class SaveManagerTests
{
    private readonly Dictionary<int, string> _storage = new();

    private SaveManager CreateManager()
    {
        return new SaveManager(
            loadFn: slot => _storage.TryGetValue(slot, out var json) ? json : null,
            saveFn: (slot, json) => _storage[slot] = json,
            deleteFn: slot => _storage.Remove(slot)
        );
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void SaveSlot_LoadSlot_Roundtrip_PreservesAllFields()
    {
        var manager = CreateManager();
        var data = new SaveData
        {
            PlayerName = "LINK",
            MaxHP = 16,
            DeathCount = 5,
            QuestNumber = 2,
            SwordLevel = 3,
            HasBoomerang = true,
            HasMagicalBoomerang = true,
            HasBow = true,
            HasSilverArrow = true,
            MaxBombs = 16,
            HasBlueCandle = true,
            HasRedCandle = true,
            HasWand = true,
            HasBook = true,
            HasRaft = true,
            HasLadder = true,
            HasStepladder = true,
            HasRecorder = true,
            HasPowerBracelet = true,
            HasBlueRing = true,
            HasRedRing = true,
            HasMagicShield = true,
            HasMagicKey = true,
            HasLetter = true,
            HasFood = true,
            TriforcePieces = new HashSet<int> { 1, 3, 5, 7 },
            CompletedDungeons = new HashSet<int> { 1, 2, 3 }
        };

        manager.SaveSlot(1, data);
        var loaded = manager.LoadSlot(1);

        loaded.Should().NotBeNull();
        loaded!.PlayerName.Should().Be("LINK");
        loaded.MaxHP.Should().Be(16);
        loaded.DeathCount.Should().Be(5);
        loaded.QuestNumber.Should().Be(2);
        loaded.SwordLevel.Should().Be(3);
        loaded.HasBoomerang.Should().BeTrue();
        loaded.HasMagicalBoomerang.Should().BeTrue();
        loaded.HasBow.Should().BeTrue();
        loaded.HasSilverArrow.Should().BeTrue();
        loaded.MaxBombs.Should().Be(16);
        loaded.HasBlueCandle.Should().BeTrue();
        loaded.HasRedCandle.Should().BeTrue();
        loaded.HasWand.Should().BeTrue();
        loaded.HasBook.Should().BeTrue();
        loaded.HasRaft.Should().BeTrue();
        loaded.HasLadder.Should().BeTrue();
        loaded.HasStepladder.Should().BeTrue();
        loaded.HasRecorder.Should().BeTrue();
        loaded.HasPowerBracelet.Should().BeTrue();
        loaded.HasBlueRing.Should().BeTrue();
        loaded.HasRedRing.Should().BeTrue();
        loaded.HasMagicShield.Should().BeTrue();
        loaded.HasMagicKey.Should().BeTrue();
        loaded.HasLetter.Should().BeTrue();
        loaded.HasFood.Should().BeTrue();
        loaded.TriforcePieces.Should().BeEquivalentTo(new[] { 1, 3, 5, 7 });
        loaded.CompletedDungeons.Should().BeEquivalentTo(new[] { 1, 2, 3 });
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void LoadSlot_ReturnsNull_ForMissingSlot()
    {
        var manager = CreateManager();
        manager.LoadSlot(1).Should().BeNull();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void DeleteSlot_ClearsData()
    {
        var manager = CreateManager();
        var data = new SaveData { PlayerName = "TEST" };
        manager.SaveSlot(2, data);
        manager.LoadSlot(2).Should().NotBeNull();

        manager.DeleteSlot(2);
        manager.LoadSlot(2).Should().BeNull();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void GetAllSlots_ReturnsCorrectArray()
    {
        var manager = CreateManager();
        manager.SaveSlot(1, new SaveData { PlayerName = "AAA" });
        manager.SaveSlot(3, new SaveData { PlayerName = "CCC" });

        var slots = manager.GetAllSlots();

        slots.Should().HaveCount(3);
        slots[0].Should().NotBeNull();
        slots[0]!.PlayerName.Should().Be("AAA");
        slots[1].Should().BeNull();
        slots[2].Should().NotBeNull();
        slots[2]!.PlayerName.Should().Be("CCC");
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void SaveData_Version_DefaultsTo1()
    {
        var data = new SaveData();
        data.Version.Should().Be(1);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void TriforcePieces_HashSet_RoundtripsCorrectly()
    {
        var manager = CreateManager();
        var data = new SaveData
        {
            PlayerName = "TRI",
            TriforcePieces = new HashSet<int> { 2, 4, 6, 8 }
        };

        manager.SaveSlot(1, data);
        var loaded = manager.LoadSlot(1);

        loaded!.TriforcePieces.Should().HaveCount(4);
        loaded.TriforcePieces.Should().Contain(2);
        loaded.TriforcePieces.Should().Contain(4);
        loaded.TriforcePieces.Should().Contain(6);
        loaded.TriforcePieces.Should().Contain(8);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void PopulateFromInventory_CopiesCorrectFields()
    {
        var inventory = new Inventory
        {
            SwordLevel = 2,
            HasBoomerang = true,
            HasBow = true,
            HasBlueRing = true,
            MaxBombs = 12,
            HasMagicKey = true,
            HasLetter = true,
            HasFood = true
        };
        inventory.AddTriforcePiece(1);
        inventory.AddTriforcePiece(5);

        var data = new SaveData();
        SaveManager.PopulateFromInventory(data, inventory);

        data.SwordLevel.Should().Be(2);
        data.HasBoomerang.Should().BeTrue();
        data.HasBow.Should().BeTrue();
        data.HasBlueRing.Should().BeTrue();
        data.MaxBombs.Should().Be(12);
        data.HasMagicKey.Should().BeTrue();
        data.HasLetter.Should().BeTrue();
        data.HasFood.Should().BeTrue();
        data.TriforcePieces.Should().Contain(1);
        data.TriforcePieces.Should().Contain(5);
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void ApplyToInventory_RestoresCorrectFields()
    {
        var data = new SaveData
        {
            SwordLevel = 3,
            HasBoomerang = true,
            HasMagicalBoomerang = true,
            HasRedCandle = true,
            HasWand = true,
            HasBook = true,
            HasRaft = true,
            MaxBombs = 16,
            TriforcePieces = new HashSet<int> { 1, 2, 3 }
        };

        var inventory = new Inventory();
        SaveManager.ApplyToInventory(data, inventory);

        inventory.SwordLevel.Should().Be(3);
        inventory.HasBoomerang.Should().BeTrue();
        inventory.HasMagicalBoomerang.Should().BeTrue();
        inventory.HasRedCandle.Should().BeTrue();
        inventory.HasWand.Should().BeTrue();
        inventory.HasBook.Should().BeTrue();
        inventory.HasRaft.Should().BeTrue();
        inventory.MaxBombs.Should().Be(16);
        inventory.HasTriforcePiece(1).Should().BeTrue();
        inventory.HasTriforcePiece(2).Should().BeTrue();
        inventory.HasTriforcePiece(3).Should().BeTrue();
    }

    [Fact]
    [Trait("Category", "Phase4")]
    public void SaveData_DoesNotInclude_TransientFields()
    {
        // Verify SaveData model has no position, rupees, keys, or bombs fields
        var data = new SaveData();
        var json = JsonSerializer.Serialize(data);

        // These transient NES fields should NOT be in save data
        json.Should().NotContain("\"X\":");
        json.Should().NotContain("\"Y\":");
        json.Should().NotContain("\"RupeeCount\":");
        json.Should().NotContain("\"BombCount\":");
        json.Should().NotContain("\"KeyCount\":");
    }
}
