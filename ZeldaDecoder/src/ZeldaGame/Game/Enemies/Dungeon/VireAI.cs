using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Vire AI: Flies diagonally like Keese but when killed, spawns 2 Keese at position.
/// Uses OnSpawnChildren callback to add children to EnemyManager.
/// </summary>
public sealed class VireAI : EnemyBase
{
    private int _dx;
    private int _dy;
    private int _directionTimer;

    /// <summary>
    /// Callback invoked when Vire dies -- spawns 2 Keese.
    /// </summary>
    public Action<List<EnemyInstance>>? OnSpawnChildren { get; set; }

    public VireAI(EnemyInstance instance) : base(instance)
    {
        PickRandomDiagonal();
        _directionTimer = 30 + Random.Shared.Next(30);
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        _directionTimer--;
        if (_directionTimer <= 0)
        {
            PickRandomDiagonal();
            _directionTimer = 30 + Random.Shared.Next(30);
        }

        int newX = Instance.X + _dx * Instance.Speed;
        int newY = Instance.Y + _dy * Instance.Speed;

        // Bounce off edges
        if (newX < 8 || newX > 232)
        {
            _dx = -_dx;
            newX = Instance.X + _dx * Instance.Speed;
        }
        if (newY < 8 || newY > 152)
        {
            _dy = -_dy;
            newY = Instance.Y + _dy * Instance.Speed;
        }

        Instance.X = Math.Clamp(newX, 8, 232);
        Instance.Y = Math.Clamp(newY, 8, 152);
        Instance.IsMoving = true;

        Instance.AnimationTimer++;
        if (Instance.AnimationTimer >= 6)
        {
            Instance.AnimationTimer = 0;
            Instance.AnimationFrame = (Instance.AnimationFrame + 1) % 2;
        }
    }

    /// <summary>
    /// Called when Vire is killed -- spawns 2 Keese at position.
    /// </summary>
    public void OnDeath()
    {
        var children = new List<EnemyInstance>();
        for (int i = 0; i < 2; i++)
        {
            var keese = new EnemyInstance
            {
                X = Instance.X + (i == 0 ? -4 : 4),
                Y = Instance.Y
            };
            keese.ApplyStats("Keese");
            var ai = new KeeseAI(keese);
            keese.AI = ai;
            children.Add(keese);
        }

        OnSpawnChildren?.Invoke(children);
    }

    private void PickRandomDiagonal()
    {
        _dx = Random.Shared.Next(2) == 0 ? -1 : 1;
        _dy = Random.Shared.Next(2) == 0 ? -1 : 1;
    }
}
