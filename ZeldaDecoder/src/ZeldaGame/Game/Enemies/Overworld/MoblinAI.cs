using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>
/// Moblin AI: Wanders randomly, fires arrow projectile in facing direction.
/// Red: speed 1, Blue: speed 2. Shot interval ~90 frames.
/// </summary>
public sealed class MoblinAI : EnemyBase
{
    private const int ShotInterval = 90;
    private int _shotTimer;
    private readonly int _projectileSpeed;

    public MoblinAI(EnemyInstance instance, bool isBlue) : base(instance)
    {
        _shotTimer = ShotInterval;
        _projectileSpeed = isBlue ? 4 : 3;
        instance.ObjectTimer = 32;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        Wander(collision);

        _shotTimer--;
        if (_shotTimer <= 0)
        {
            FireProjectile(Instance.Facing, _projectileSpeed, damage: 1, projectileType: "arrow");
            _shotTimer = ShotInterval + Random.Shared.Next(30);
        }
    }
}
