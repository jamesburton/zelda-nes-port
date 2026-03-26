using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Stalfos AI: Simple random walk, vulnerable from all directions, no projectiles.
/// Basically a walking target -- the simplest dungeon enemy.
/// </summary>
public sealed class StalfosAI : EnemyBase
{
    public StalfosAI(EnemyInstance instance) : base(instance)
    {
        instance.ObjectTimer = 32;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        Wander(collision);
    }
}
