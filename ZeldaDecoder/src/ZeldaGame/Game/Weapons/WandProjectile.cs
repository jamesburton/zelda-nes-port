using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Weapons;

/// <summary>
/// Wand projectile. Fires in facing direction like arrow.
/// Deals 2 damage. If player has Book, creates fire trail at impact point.
/// One on screen at a time.
/// </summary>
public sealed class WandProjectile : Projectile
{
    private const int Speed = 3;
    private readonly bool _hasBook;

    /// <summary>
    /// If the wand hit an enemy and hasBook, this holds the spawned fire projectile.
    /// WeaponSystem should add it to the active projectiles list.
    /// </summary>
    public CandleFire? SpawnedFire { get; private set; }

    public WandProjectile(int x, int y, Direction direction, bool hasBook)
    {
        X = x;
        Y = y;
        Direction = direction;
        Damage = WeaponDamage.WandBeam;
        _hasBook = hasBook;
    }

    public override void Update(List<EnemyInstance> enemies, CollisionMap collision)
    {
        if (!IsActive) return;

        MoveInDirection(Speed);
        CheckOffScreen();

        if (!IsActive) return;

        if (CheckEnemyHits(enemies))
        {
            IsActive = false;

            if (_hasBook)
            {
                SpawnedFire = new CandleFire(X, Y, Direction);
            }
        }
    }
}
