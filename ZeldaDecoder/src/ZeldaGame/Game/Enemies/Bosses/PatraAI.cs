using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Patra - Boss of Dungeon 9.
/// 8 orbiting pieces circle the core. Two orbit patterns:
/// 2D circle and 3D ellipse. Kill all 8 pieces first (each takes
/// 1 sword hit). Then core is vulnerable (11 HP sword hits).
/// Pieces fly in formation, not independently.
/// </summary>
public sealed class PatraAI : BossBase
{
    private const int PieceCount = 8;
    private readonly bool[] _pieceAlive = new bool[PieceCount];
    private double _orbitAngle;
    private const double OrbitSpeed = 0.05;
    private const int OrbitRadius = 32;

    /// <summary>Piece positions (relative to core).</summary>
    public (int x, int y)[] PiecePositions { get; } = new (int, int)[PieceCount];

    public PatraAI(EnemyInstance instance, int dungeonNumber) : base(instance, dungeonNumber)
    {
        for (int i = 0; i < PieceCount; i++)
            _pieceAlive[i] = true;
    }

    /// <summary>Number of pieces still alive.</summary>
    public int AlivePieceCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < PieceCount; i++)
                if (_pieceAlive[i]) count++;
            return count;
        }
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (IsDefeated || !Instance.IsAlive) return;

        // Slow movement around room center
        Instance.ObjectTimer++;
        int centerX = 128 + (int)(Math.Sin(Instance.ObjectTimer * 0.01) * 40);
        int centerY = 88 + (int)(Math.Cos(Instance.ObjectTimer * 0.015) * 20);
        MoveToward(centerX, centerY, 1);

        // Update orbit angle
        _orbitAngle += OrbitSpeed;

        // Update piece positions
        for (int i = 0; i < PieceCount; i++)
        {
            if (!_pieceAlive[i]) continue;

            double angle = _orbitAngle + (i * Math.PI * 2.0 / PieceCount);
            // 3D ellipse effect: radius oscillates
            double r = OrbitRadius * (0.8 + 0.2 * Math.Sin(angle * 2));
            int px = Instance.X + (int)(Math.Cos(angle) * r);
            int py = Instance.Y + (int)(Math.Sin(angle) * r * 0.6); // Elliptical
            PiecePositions[i] = (px, py);
        }
    }

    /// <summary>
    /// Destroy a piece by index (each piece dies in 1 sword hit).
    /// </summary>
    public void DestroyPiece(int index)
    {
        if (index >= 0 && index < PieceCount)
            _pieceAlive[index] = false;
    }

    public bool IsPieceAlive(int index) => index >= 0 && index < PieceCount && _pieceAlive[index];

    /// <summary>
    /// Override: core is invulnerable while any piece is alive.
    /// After all pieces dead, core takes sword damage.
    /// </summary>
    public override bool TakeDamage(int damage, string weaponType)
    {
        if (IsDefeated) return false;

        // Core invulnerable while pieces alive
        if (AlivePieceCount > 0)
            return false;

        // Only sword damages core
        if (weaponType != "Sword")
            return false;

        return base.TakeDamage(damage, weaponType);
    }
}
