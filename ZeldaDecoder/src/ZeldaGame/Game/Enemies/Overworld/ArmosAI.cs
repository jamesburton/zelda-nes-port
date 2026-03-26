using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>Stub for TDD RED phase.</summary>
public sealed class ArmosAI : EnemyBase
{
    public bool IsActivated { get; private set; }
    public ArmosAI(EnemyInstance instance) : base(instance) { }
    public override void Update(PlayerState player, CollisionMap collision) { }
}
