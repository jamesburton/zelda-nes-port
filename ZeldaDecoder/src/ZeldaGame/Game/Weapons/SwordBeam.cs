using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Weapons;

/// <summary>
/// Sword beam projectile. Fires only when player has full HP.
/// Travels in facing direction at ~3px/frame. Destroyed on enemy hit or off-screen.
/// </summary>
public sealed class SwordBeam : Projectile
{
    private const int Speed = 3;

    public SwordBeam(int x, int y, Direction direction)
    {
        X = x;
        Y = y;
        Direction = direction;
        Damage = WeaponDamage.SwordBeam;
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
