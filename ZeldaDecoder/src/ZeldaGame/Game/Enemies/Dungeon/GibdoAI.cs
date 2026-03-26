using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Gibdo AI: Walks randomly, no projectiles. High HP (6).
/// Functionally similar to Stalfos but much tankier -- a mummy enemy.
/// </summary>
public sealed class GibdoAI : EnemyBase
{
    public GibdoAI(EnemyInstance instance) : base(instance)
    {
        instance.ObjectTimer = 32;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        Wander(collision, directionInterval: 48); // Slower direction changes than Stalfos
    }
}
