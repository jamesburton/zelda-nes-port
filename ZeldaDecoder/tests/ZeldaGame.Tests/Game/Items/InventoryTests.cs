using FluentAssertions;
using ZeldaGame.Engine;
using ZeldaGame.Game.Items;
using ZeldaGame.Game.Player;

namespace ZeldaGame.Tests.Game.Items;

public class InventoryTests
{
    [Fact]
    public void Inventory_DefaultState_NoItems()
    {
        var inv = new Inventory();
        inv.SwordLevel.Should().Be(0);
        inv.HasBoomerang.Should().BeFalse();
        inv.HasBow.Should().BeFalse();
        inv.BombCount.Should().Be(0);
        inv.RupeeCount.Should().Be(0);
    }

    [Fact]
    public void Inventory_EquipBItem()
    {
        var inv = new Inventory();
        inv.HasBoomerang = true;
        inv.EquippedBItem = ItemId.Boomerang;

        inv.EquippedBItem.Should().Be(ItemId.Boomerang);
    }

    [Fact]
    public void Inventory_ConsumeRupee_Success()
    {
        var inv = new Inventory { RupeeCount = 5 };
        inv.ConsumeRupee().Should().BeTrue();
        inv.RupeeCount.Should().Be(4);
    }

    [Fact]
    public void Inventory_ConsumeRupee_InsufficientFails()
    {
        var inv = new Inventory { RupeeCount = 0 };
        inv.ConsumeRupee().Should().BeFalse();
        inv.RupeeCount.Should().Be(0);
    }

    [Fact]
    public void Inventory_ConsumeBomb_Success()
    {
        var inv = new Inventory { BombCount = 4 };
        inv.ConsumeBomb().Should().BeTrue();
        inv.BombCount.Should().Be(3);
    }

    [Fact]
    public void Inventory_ConsumeBomb_InsufficientFails()
    {
        var inv = new Inventory { BombCount = 0 };
        inv.ConsumeBomb().Should().BeFalse();
    }

    [Fact]
    public void Inventory_MaxBombs_Default8()
    {
        var inv = new Inventory();
        inv.MaxBombs.Should().Be(8);
    }

    [Fact]
    public void Inventory_BlueRing_HalvesDamage()
    {
        var inv = new Inventory { HasBlueRing = true };
        inv.ApplyDamageReduction(4).Should().Be(2);
    }

    [Fact]
    public void Inventory_RedRing_QuartersDamage()
    {
        var inv = new Inventory { HasRedRing = true };
        inv.ApplyDamageReduction(4).Should().Be(1);
    }

    [Fact]
    public void Inventory_NoRing_FullDamage()
    {
        var inv = new Inventory();
        inv.ApplyDamageReduction(4).Should().Be(4);
    }

    [Fact]
    public void Inventory_DamageReduction_MinimumOne()
    {
        var inv = new Inventory { HasRedRing = true };
        inv.ApplyDamageReduction(1).Should().Be(1, "minimum 1 damage even with ring");
    }

    [Fact]
    public void Inventory_PerDungeonKeys()
    {
        var inv = new Inventory();
        inv.AddKey(1);
        inv.AddKey(1);
        inv.AddKey(3);

        inv.GetKeyCount(1).Should().Be(2);
        inv.GetKeyCount(3).Should().Be(1);
        inv.GetKeyCount(5).Should().Be(0);
    }

    [Fact]
    public void Inventory_ConsumeKey_Success()
    {
        var inv = new Inventory();
        inv.AddKey(1);
        inv.ConsumeKey(1).Should().BeTrue();
        inv.GetKeyCount(1).Should().Be(0);
    }

    [Fact]
    public void Inventory_ConsumeKey_InsufficientFails()
    {
        var inv = new Inventory();
        inv.ConsumeKey(1).Should().BeFalse();
    }

    [Fact]
    public void PlayerState_HasInventory()
    {
        var player = new PlayerState();
        player.Inventory.Should().NotBeNull();
        player.Inventory.Should().BeOfType<Inventory>();
    }
}
