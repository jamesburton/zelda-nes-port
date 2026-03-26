using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Weapons;

/// <summary>
/// Boomerang projectile. Flies outward ~4 tiles (64px), then arcs diagonally
/// back toward player position with independent X/Y axis tracking.
/// Stuns enemies (StunTimer=60). Magical boomerang has longer range (~8 tiles = 128px).
/// One on screen at a time. Kills Gels/Keese (damage=1 for weak enemies).
/// </summary>
public sealed class Boomerang : Projectile
{
    private const int Speed = 3;
    private const int NormalRange = 64;   // ~4 tiles
    private const int MagicalRange = 128; // ~8 tiles

    private int _distanceTraveled;
    private int _playerX;
    private int _playerY;

    public bool IsReturning { get; private set; }
    public int MaxRange { get; }

    public Boomerang(int x, int y, Direction direction, bool isMagical, int playerX, int playerY)
    {
        X = x;
        Y = y;
        Direction = direction;
        Damage = WeaponDamage.Boomerang;
        MaxRange = isMagical ? MagicalRange : NormalRange;
        _playerX = playerX;
        _playerY = playerY;
    }

    public override void Update(List<EnemyInstance> enemies, CollisionMap collision)
    {
        UpdateWithPlayer(enemies, collision, null);
    }

    /// <summary>
    /// Update with current player position for return tracking.
    /// </summary>
    public void UpdateWithPlayer(List<EnemyInstance> enemies, CollisionMap collision, PlayerState? player)
    {
        if (!IsActive) return;

        if (player != null)
        {
            _playerX = player.X;
            _playerY = player.Y;
        }

        if (!IsReturning)
        {
            // Outward phase
            MoveInDirection(Speed);
            _distanceTraveled += Speed;

            if (_distanceTraveled >= MaxRange)
                IsReturning = true;
        }
        else
        {
            // Return phase: move toward player on each axis independently
            int dx = _playerX - X;
            int dy = _playerY - Y;

            if (dx != 0) X += dx > 0 ? Math.Min(Speed, dx) : Math.Max(-Speed, dx);
            if (dy != 0) Y += dy > 0 ? Math.Min(Speed, dy) : Math.Max(-Speed, dy);

            // Caught by player
            if (Math.Abs(dx) <= Speed && Math.Abs(dy) <= Speed)
                IsActive = false;
        }

        CheckOffScreen();
        if (IsActive)
            CheckEnemyHits(enemies);
    }

    protected override void OnEnemyHit(EnemyInstance enemy)
    {
        // Boomerang stuns rather than damages
        enemy.StunTimer = 60;
        enemy.HitFlashTimer = 8;
        // Reverses direction on hit
        IsReturning = true;
    }
}
