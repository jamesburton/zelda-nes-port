using FluentAssertions;
using ZeldaGame.Game.Items;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.World;

public class DungeonProgressionTests
{
    private readonly DungeonProgression _progression = new();
    private readonly Inventory _inventory = new();

    // --- Key consumption ---

    [Fact]
    public void UseKey_WithAvailableKey_DecrementsAndUnlocksDoor()
    {
        _inventory.AddKey(1);
        var result = _progression.UseKey(1, 0x12, DungeonDirection.North, _inventory);

        result.Should().BeTrue();
        _inventory.GetKeyCount(1).Should().Be(0);
        _progression.GetDoorState(1, 0x12, DungeonDirection.North).Should().Be(DoorState.Open);
    }

    [Fact]
    public void UseKey_WithNoKeys_ReturnsFalse()
    {
        var result = _progression.UseKey(1, 0x12, DungeonDirection.North, _inventory);

        result.Should().BeFalse();
        _progression.GetDoorState(1, 0x12, DungeonDirection.North).Should().NotBe(DoorState.Open);
    }

    [Fact]
    public void UseKey_MagicKeyNeverConsumed()
    {
        _inventory.HasMagicKey = true;
        var result = _progression.UseKey(1, 0x12, DungeonDirection.North, _inventory);

        result.Should().BeTrue();
        _progression.GetDoorState(1, 0x12, DungeonDirection.North).Should().Be(DoorState.Open);
    }

    [Fact]
    public void UseKey_DoorStaysPermanentlyOpen()
    {
        _inventory.AddKey(1);
        _progression.UseKey(1, 0x12, DungeonDirection.North, _inventory);

        _progression.GetDoorState(1, 0x12, DungeonDirection.North).Should().Be(DoorState.Open);
    }

    // --- Shutter doors ---

    [Fact]
    public void ShutterDoor_OpensWhenAllEnemiesCleared()
    {
        _progression.SetDoorState(1, 0x20, DungeonDirection.South, DoorState.Shutter);
        _progression.OnRoomEntry(1, 0x20, enemyCount: 3);

        _progression.CheckShutterDoor(1, 0x20, aliveEnemyCount: 0)
            .Should().BeTrue();
        _progression.GetDoorState(1, 0x20, DungeonDirection.South).Should().Be(DoorState.Open);
    }

    [Fact]
    public void ShutterDoor_StaysClosedWithEnemiesAlive()
    {
        _progression.SetDoorState(1, 0x20, DungeonDirection.South, DoorState.Shutter);
        _progression.OnRoomEntry(1, 0x20, enemyCount: 3);

        _progression.CheckShutterDoor(1, 0x20, aliveEnemyCount: 1)
            .Should().BeFalse();
        _progression.GetDoorState(1, 0x20, DungeonDirection.South).Should().Be(DoorState.Shutter);
    }

    [Fact]
    public void ShutterDoor_NoEnemyRoom_DoesNotOpen()
    {
        _progression.SetDoorState(1, 0x20, DungeonDirection.South, DoorState.Shutter);
        _progression.OnRoomEntry(1, 0x20, enemyCount: 0);

        _progression.CheckShutterDoor(1, 0x20, aliveEnemyCount: 0)
            .Should().BeFalse();
    }

    // --- Triforce tracking ---

    [Fact]
    public void CollectTriforce_TracksPiecesPerDungeon()
    {
        _progression.CollectTriforce(1);
        _progression.CollectTriforce(3);

        _progression.HasTriforce(1).Should().BeTrue();
        _progression.HasTriforce(2).Should().BeFalse();
        _progression.HasTriforce(3).Should().BeTrue();
        _progression.AllTriforceCollected().Should().BeFalse();
    }

    [Fact]
    public void AllTriforceCollected_RequiresAll8Pieces()
    {
        for (int i = 1; i <= 8; i++)
            _progression.CollectTriforce(i);

        _progression.AllTriforceCollected().Should().BeTrue();
    }

    [Fact]
    public void AllTriforceCollected_7PiecesNotEnough()
    {
        for (int i = 1; i <= 7; i++)
            _progression.CollectTriforce(i);

        _progression.AllTriforceCollected().Should().BeFalse();
    }

    // --- Dungeon 9 access requires all 8 triforce pieces ---

    [Fact]
    public void CheckDungeonAccess_Dungeon9_RequiresAllTriforce()
    {
        _progression.CheckDungeonAccess(9, _inventory).Should().BeFalse();

        for (int i = 1; i <= 8; i++)
            _progression.CollectTriforce(i);

        _progression.CheckDungeonAccess(9, _inventory).Should().BeTrue();
    }

    // --- Item gate checks ---

    [Fact]
    public void CheckDungeonAccess_Dungeons1To4_AlwaysAccessible()
    {
        for (int d = 1; d <= 4; d++)
            _progression.CheckDungeonAccess(d, _inventory).Should().BeTrue($"Dungeon {d} should be accessible from start");
    }

    [Fact]
    public void CheckDungeonAccess_LaterDungeons_RequireItems()
    {
        _progression.CheckDungeonAccess(5, _inventory).Should().BeFalse();
        _inventory.HasRaft = true;
        _progression.CheckDungeonAccess(5, _inventory).Should().BeTrue();
    }

    [Fact]
    public void CheckDungeonAccess_Dungeon6_RequiresLadder()
    {
        _progression.CheckDungeonAccess(6, _inventory).Should().BeFalse();
        _inventory.HasLadder = true;
        _progression.CheckDungeonAccess(6, _inventory).Should().BeTrue();
    }

    // --- Bombable walls ---

    [Fact]
    public void BombableWall_OpensOnExplosion()
    {
        _progression.SetDoorState(1, 0x10, DungeonDirection.East, DoorState.Bombed);

        _progression.RevealBombableWall(1, 0x10, DungeonDirection.East);

        _progression.GetDoorState(1, 0x10, DungeonDirection.East).Should().Be(DoorState.Open);
    }

    [Fact]
    public void BombableWall_TracksDiscoveredSecrets()
    {
        _progression.RevealBombableWall(1, 0x10, DungeonDirection.East);

        _progression.IsSecretRevealed(1, 0x10, DungeonDirection.East).Should().BeTrue();
    }
}
