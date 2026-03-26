using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Keese AI: Flies in diagonal patterns, changes direction on wall hit or timer.
/// Low HP (1). Never drops items (group X). Bat-like dungeon enemy.
/// </summary>
public sealed class KeeseAI : EnemyBase
{
    private int _dx;
    private int _dy;
    private int _directionTimer;

    public KeeseAI(EnemyInstance instance) : base(instance)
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

        // Bounce off screen edges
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

        // Update animation
        Instance.AnimationTimer++;
        if (Instance.AnimationTimer >= 6)
        {
            Instance.AnimationTimer = 0;
            Instance.AnimationFrame = (Instance.AnimationFrame + 1) % 2;
        }
    }

    private void PickRandomDiagonal()
    {
        _dx = Random.Shared.Next(2) == 0 ? -1 : 1;
        _dy = Random.Shared.Next(2) == 0 ? -1 : 1;
    }
}
