using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>
/// Lynel AI: Walks toward player, fires sword beam projectile every ~60 frames.
/// Fastest and toughest overworld enemy. Red=2dmg, Blue=4dmg.
/// </summary>
public sealed class LynelAI : EnemyBase
{
    private const int ShotInterval = 60;
    private int _shotTimer;
    private readonly int _projectileDamage;

    public LynelAI(EnemyInstance instance, bool isBlue) : base(instance)
    {
        _shotTimer = ShotInterval;
        _projectileDamage = isBlue ? 4 : 2;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        ChasePlayer(player, collision);

        _shotTimer--;
        if (_shotTimer <= 0)
        {
            FireProjectile(Instance.Facing, 3, _projectileDamage, "swordbeam");
            _shotTimer = ShotInterval + Random.Shared.Next(20);
        }
    }
}
