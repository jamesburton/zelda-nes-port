using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Manhandla - Boss of Dungeon 3.
/// 4-petal flower + center. Each petal has 3 HP.
/// Center bomb kills all petals instantly. Speeds up as petals die
/// (speed = 5 - alivePetalCount). Petals fire seed projectiles.
/// When all petals gone, center dies.
/// </summary>
public sealed class ManhandlaAI : BossBase
{
    /// <summary>Petal HP values (4 petals at cardinal offsets).</summary>
    private readonly int[] _petalHP = new int[4];

    /// <summary>Whether each petal is still alive.</summary>
    private readonly bool[] _petalAlive = new bool[4];

    /// <summary>Petal offset positions relative to center (N, E, S, W).</summary>
    private static readonly (int dx, int dy)[] PetalOffsets =
    {
        (0, -16),   // North
        (16, 0),    // East
        (0, 16),    // South
        (-16, 0)    // West
    };

    private int _moveTimer;
    private int _fireTimer;
    private const int FireInterval = 90;

    public ManhandlaAI(EnemyInstance instance, int dungeonNumber) : base(instance, dungeonNumber)
    {
        for (int i = 0; i < 4; i++)
        {
            _petalHP[i] = 3;
            _petalAlive[i] = true;
        }
        _moveTimer = 30;
        _fireTimer = FireInterval;
        Instance.Facing = RandomDirection();
    }

    /// <summary>Number of petals still alive.</summary>
    public int AlivePetalCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < 4; i++)
                if (_petalAlive[i]) count++;
            return count;
        }
    }

    /// <summary>Current movement speed (5 - alive petal count).</summary>
    public int CurrentSpeed => 5 - AlivePetalCount;

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (IsDefeated || !Instance.IsAlive) return;

        // Check if all petals dead -> boss dead
        if (AlivePetalCount == 0)
        {
            Instance.HP = 0;
            Instance.IsAlive = false;
            OnDefeated();
            return;
        }

        // Movement (speed increases as petals die)
        Instance.Speed = Math.Max(1, CurrentSpeed);
        _moveTimer--;
        if (_moveTimer <= 0)
        {
            Instance.Facing = RandomDirection();
            _moveTimer = 30 + Random.Shared.Next(30);
        }
        MoveInFacing(collision);

        // Petals fire seeds
        _fireTimer--;
        if (_fireTimer <= 0)
        {
            FirePetalSeeds();
            _fireTimer = FireInterval;
        }
    }

    /// <summary>
    /// Destroy a specific petal by index.
    /// </summary>
    public void DestroyPetal(int petalIndex)
    {
        if (petalIndex < 0 || petalIndex >= 4) return;
        _petalAlive[petalIndex] = false;
        _petalHP[petalIndex] = 0;
    }

    /// <summary>
    /// Damage a specific petal. Returns true if petal was hit.
    /// </summary>
    public bool DamagePetal(int petalIndex, int damage)
    {
        if (petalIndex < 0 || petalIndex >= 4) return false;
        if (!_petalAlive[petalIndex]) return false;

        _petalHP[petalIndex] -= damage;
        if (_petalHP[petalIndex] <= 0)
        {
            DestroyPetal(petalIndex);
        }
        return true;
    }

    /// <summary>
    /// Hit the center with a weapon. Bomb kills all petals instantly.
    /// </summary>
    public void HitCenter(int damage, string weaponType)
    {
        if (weaponType == "Bomb")
        {
            // Bomb at center kills all petals
            for (int i = 0; i < 4; i++)
                DestroyPetal(i);
        }
    }

    /// <summary>
    /// Get petal world position for petal index.
    /// </summary>
    public (int x, int y) GetPetalPosition(int petalIndex)
    {
        if (petalIndex < 0 || petalIndex >= 4) return (Instance.X, Instance.Y);
        var offset = PetalOffsets[petalIndex];
        return (Instance.X + offset.dx, Instance.Y + offset.dy);
    }

    public bool IsPetalAlive(int index) => index >= 0 && index < 4 && _petalAlive[index];

    private void FirePetalSeeds()
    {
        for (int i = 0; i < 4; i++)
        {
            if (!_petalAlive[i]) continue;

            var (px, py) = GetPetalPosition(i);
            Direction dir = i switch
            {
                0 => Direction.Up,
                1 => Direction.Right,
                2 => Direction.Down,
                3 => Direction.Left,
                _ => Direction.Down
            };

            PendingProjectiles.Add(new EnemyProjectile
            {
                X = px,
                Y = py,
                Direction = dir,
                Speed = 2,
                Damage = 1,
                ProjectileType = "seed",
                IsActive = true
            });
        }
    }

    /// <summary>
    /// Override: Manhandla itself doesn't take direct damage. Damage goes to petals or center.
    /// </summary>
    public override bool TakeDamage(int damage, string weaponType)
    {
        return false; // Must target petals or center specifically
    }
}
