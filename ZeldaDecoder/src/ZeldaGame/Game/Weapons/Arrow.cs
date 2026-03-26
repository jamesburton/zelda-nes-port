using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Weapons;

/// <summary>
/// Arrow projectile. Fires in facing direction. One on screen at a time.
/// Destroyed on enemy hit or off-screen. Deals 2 damage (silver arrow: 4).
/// Consumes 1 rupee from inventory on fire (handled by WeaponSystem).
/// </summary>
public sealed class Arrow : Projectile
{
    private const int Speed = 4;

    public Arrow(int x, int y, Direction direction, bool isSilver)
    {
        X = x;
        Y = y;
        Direction = direction;
        Damage = isSilver ? WeaponDamage.SilverArrow : WeaponDamage.Arrow;
    }

    public override void Update(List<EnemyInstance> enemies, CollisionMap collision)
    {
        if (!IsActive) return;

        MoveInDirection(Speed);
        CheckOffScreen();

        if (!IsActive) return;

        if (CheckEnemyHits(enemies))
            IsActive = false; // Destroyed on hit
    }
}
