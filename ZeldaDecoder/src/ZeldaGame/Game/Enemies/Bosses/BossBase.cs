using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Abstract base class for all dungeon bosses.
/// Extends EnemyBase with boss-specific lifecycle: IsBoss flag,
/// heart container drop on defeat, room-locked behavior, and
/// defeat persistence tracking.
/// </summary>
public abstract class BossBase : EnemyBase
{
    /// <summary>True for all boss enemies (used by room door locking).</summary>
    public bool IsBoss => true;

    /// <summary>Whether this boss has been defeated.</summary>
    public bool IsDefeated { get; protected set; }

    /// <summary>Whether a heart container was dropped on defeat.</summary>
    public bool DroppedHeartContainer { get; private set; }

    /// <summary>X position of dropped heart container.</summary>
    public int HeartContainerX { get; private set; }

    /// <summary>Y position of dropped heart container.</summary>
    public int HeartContainerY { get; private set; }

    /// <summary>Dungeon number this boss belongs to.</summary>
    public int DungeonNumber { get; }

    /// <summary>Boss phase state for multi-phase mechanics.</summary>
    public int Phase { get; protected set; }

    protected BossBase(EnemyInstance instance, int dungeonNumber) : base(instance)
    {
        DungeonNumber = dungeonNumber;
    }

    /// <summary>
    /// Attempt to deal damage to this boss. Returns true if damage was accepted.
    /// Subclasses override to implement weapon-specific vulnerability rules.
    /// </summary>
    public virtual bool TakeDamage(int damage, string weaponType)
    {
        if (IsDefeated) return false;
        if (damage <= 0) return false;

        Instance.HP -= damage;
        Instance.HitFlashTimer = 8;

        if (Instance.HP <= 0)
        {
            Instance.HP = 0;
            Instance.IsAlive = false;
            OnDefeated();
        }

        return true;
    }

    /// <summary>
    /// Called when boss HP reaches 0. Drops HeartContainer and sets defeated state.
    /// </summary>
    protected virtual void OnDefeated()
    {
        IsDefeated = true;
        DroppedHeartContainer = true;
        HeartContainerX = Instance.X;
        HeartContainerY = Instance.Y;
    }

    /// <summary>
    /// External check for defeat state (e.g., when HP set externally).
    /// </summary>
    public void CheckDefeated()
    {
        if (!Instance.IsAlive && !IsDefeated)
        {
            OnDefeated();
        }
    }
}
