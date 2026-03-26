using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Goriya AI: Walks randomly, throws boomerang at player periodically.
/// Red speed=1 (slower), Blue speed=2 (faster). Boomerang stuns enemies on hit.
/// </summary>
public sealed class GoriyaAI : EnemyBase
{
    private readonly bool _isBlue;
    private int _boomerangTimer;
    private const int BoomerangInterval = 120;

    public GoriyaAI(EnemyInstance instance, bool isBlue) : base(instance)
    {
        _isBlue = isBlue;
        _boomerangTimer = BoomerangInterval;
        instance.ObjectTimer = 32;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        Wander(collision);

        _boomerangTimer--;
        if (_boomerangTimer <= 0)
        {
            ThrowBoomerangAtPlayer(player);
            _boomerangTimer = BoomerangInterval + Random.Shared.Next(60);
        }
    }

    private void ThrowBoomerangAtPlayer(PlayerState player)
    {
        int dx = player.X - Instance.X;
        int dy = player.Y - Instance.Y;

        Direction dir;
        if (Math.Abs(dx) >= Math.Abs(dy))
            dir = dx >= 0 ? Direction.Right : Direction.Left;
        else
            dir = dy >= 0 ? Direction.Down : Direction.Up;

        int speed = _isBlue ? 4 : 3;
        FireProjectile(dir, speed, damage: 1, projectileType: "boomerang");
    }
}
