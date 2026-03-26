using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Gel/Zol AI: Gels wander slowly, die to boomerang.
/// Zols wander and when killed, spawn 2 Gels at their position.
/// OnSpawnChildren callback lets EnemyManager add the children to the active enemy list.
/// </summary>
public sealed class GelZolAI : EnemyBase
{
    private readonly bool _isZol;

    /// <summary>
    /// Callback invoked when this enemy dies and spawns children (Zol -> 2 Gels, Vire -> 2 Keese).
    /// EnemyManager sets this to add children to the active list.
    /// </summary>
    public Action<List<EnemyInstance>>? OnSpawnChildren { get; set; }

    public GelZolAI(EnemyInstance instance, bool isZol) : base(instance)
    {
        _isZol = isZol;
        instance.ObjectTimer = 48;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        // Gels and Zols both wander slowly
        Wander(collision, directionInterval: _isZol ? 40 : 60);
    }

    /// <summary>
    /// Called when this enemy dies. Zols split into 2 Gels at their position.
    /// </summary>
    public void OnDeath()
    {
        if (!_isZol) return; // Gels don't split

        var children = new List<EnemyInstance>();
        for (int i = 0; i < 2; i++)
        {
            var gel = new EnemyInstance
            {
                X = Instance.X + (i == 0 ? -4 : 4),
                Y = Instance.Y
            };
            gel.ApplyStats("Gel");
            var ai = new GelZolAI(gel, isZol: false);
            gel.AI = ai;
            children.Add(gel);
        }

        OnSpawnChildren?.Invoke(children);
    }
}
