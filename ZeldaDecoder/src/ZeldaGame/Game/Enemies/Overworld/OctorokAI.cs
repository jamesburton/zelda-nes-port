using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>
/// Octorok AI: Wanders randomly, fires rock projectile in facing direction.
/// Red: speed 1, Blue: speed 2. Shot interval ~120 frames.
/// </summary>
public sealed class OctorokAI : EnemyBase
{
    private const int ShotInterval = 120;
    private int _shotTimer;
    private readonly int _projectileSpeed;

    public OctorokAI(EnemyInstance instance, bool isBlue) : base(instance)
    {
        _shotTimer = ShotInterval;
        _projectileSpeed = isBlue ? 3 : 2;
        instance.ObjectTimer = 32;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        Wander(collision);

        _shotTimer--;
        if (_shotTimer <= 0)
        {
            FireProjectile(Instance.Facing, _projectileSpeed, damage: 1, projectileType: "rock");
            _shotTimer = ShotInterval + Random.Shared.Next(30);
        }
    }
}
