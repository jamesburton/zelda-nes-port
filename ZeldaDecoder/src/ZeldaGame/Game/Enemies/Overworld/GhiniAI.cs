using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>Stub for TDD RED phase.</summary>
public sealed class GhiniAI : EnemyBase
{
    public bool IsLeader { get; }
    public GhiniAI(EnemyInstance instance, bool isLeader) : base(instance) { IsLeader = isLeader; }
    public override void Update(PlayerState player, CollisionMap collision) { }
}
