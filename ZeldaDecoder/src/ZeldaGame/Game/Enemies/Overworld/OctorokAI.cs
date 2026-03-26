using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>Stub for TDD RED phase.</summary>
public sealed class OctorokAI : EnemyBase
{
    public OctorokAI(EnemyInstance instance, bool isBlue) : base(instance) { }
    public override void Update(PlayerState player, CollisionMap collision) { }
}
