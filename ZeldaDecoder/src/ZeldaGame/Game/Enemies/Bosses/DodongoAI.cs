using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Dodongo - Boss of Dungeon 2 (and D5 in Quest 2).
/// Walks in a fixed pattern. Immune to ALL weapons.
/// Kill method: place bomb in path, Dodongo "eats" it when bomb overlaps hitbox
/// during fuse phase. After 2 eaten bombs, enters stunned state vulnerable to sword.
/// 1 sword hit while stunned kills it.
/// </summary>
public sealed class DodongoAI : BossBase
{
    private int _directionTimer;
    private const int DirectionInterval = 60;

    /// <summary>Number of bombs eaten by Dodongo.</summary>
    public int EatenBombs { get; private set; }

    /// <summary>Whether Dodongo is currently stunned (vulnerable to sword).</summary>
    public bool IsStunned { get; private set; }

    private int _stunTimer;
    private const int StunDuration = 120;

    public DodongoAI(EnemyInstance instance, int dungeonNumber) : base(instance, dungeonNumber)
    {
        _directionTimer = DirectionInterval;
        Instance.Facing = Direction.Right;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (IsDefeated || !Instance.IsAlive) return;

        if (IsStunned)
        {
            _stunTimer--;
            if (_stunTimer <= 0)
            {
                IsStunned = false;
                EatenBombs = 0; // Reset if stun expires without being killed
            }
            return;
        }

        // Walk in fixed pattern, changing direction periodically
        _directionTimer--;
        if (_directionTimer <= 0)
        {
            Instance.Facing = RandomDirection();
            _directionTimer = DirectionInterval;
        }

        MoveInFacing(collision);
    }

    /// <summary>
    /// Attempt to eat a bomb. Returns true if the bomb was consumed.
    /// Bomb must overlap Dodongo hitbox and still have active fuse.
    /// </summary>
    public bool TryEatBomb(int bombX, int bombY, bool isFuseActive)
    {
        if (IsDefeated || IsStunned || !isFuseActive) return false;

        // Check overlap (bomb hitbox vs Dodongo hitbox)
        int dx = Math.Abs(bombX - Instance.X);
        int dy = Math.Abs(bombY - Instance.Y);

        if (dx <= EnemyInstance.HitboxSize && dy <= EnemyInstance.HitboxSize)
        {
            EatenBombs++;
            if (EatenBombs >= 2)
            {
                IsStunned = true;
                _stunTimer = StunDuration;
            }
            return true;
        }

        return false;
    }

    /// <summary>
    /// Override TakeDamage: Dodongo is immune to all weapons.
    /// Only accepts sword damage when stunned.
    /// </summary>
    public override bool TakeDamage(int damage, string weaponType)
    {
        if (IsDefeated) return false;

        // Only vulnerable when stunned, and only to sword
        if (IsStunned && weaponType == "Sword")
        {
            Instance.HP = 0;
            Instance.IsAlive = false;
            OnDefeated();
            return true;
        }

        return false; // Immune to everything else
    }
}
