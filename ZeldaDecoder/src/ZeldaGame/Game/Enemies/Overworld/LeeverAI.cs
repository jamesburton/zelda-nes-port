using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>Stub for TDD RED phase.</summary>
public sealed class LeeverAI : EnemyBase
{
    public bool IsSurfaced { get; private set; }
    public bool IsInvulnerable => !IsSurfaced;
    public LeeverAI(EnemyInstance instance, bool isBlue) : base(instance) { }
    public override void Update(PlayerState player, CollisionMap collision) { }
}
