using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>
/// Ghini AI: First Ghini is "leader" -- killing it kills all others on screen.
/// Subsequent Ghinis wander randomly. Spawned by touching gravestones.
/// </summary>
public sealed class GhiniAI : EnemyBase
{
    /// <summary>True if this is the leader Ghini (killing it kills all Ghinis).</summary>
    public bool IsLeader { get; }

    public GhiniAI(EnemyInstance instance, bool isLeader) : base(instance)
    {
        IsLeader = isLeader;
        instance.ObjectTimer = 32;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        Wander(collision, directionInterval: 48);
    }
}
