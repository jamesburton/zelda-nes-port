using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Gleeok - Boss of Dungeons 4, 6, 8.
/// Multi-headed dragon. Head count varies by dungeon (2/3/4).
/// Each head has independent HP. When a head's HP reaches 0,
/// it detaches as a severed head that flies around and shoots fireballs.
/// Body is invulnerable. All heads severed = boss dead.
/// </summary>
public sealed class GleeokAI : BossBase
{
    /// <summary>Total number of heads for this Gleeok instance.</summary>
    public int HeadCount { get; }

    private readonly int[] _headHP;
    private readonly bool[] _headAttached;

    /// <summary>Severed heads that fly independently.</summary>
    private readonly List<SeveredHead> _severedHeads = new();

    private int _fireTimer;
    private const int FireInterval = 90;
    private const int HeadHP = 8;

    public GleeokAI(EnemyInstance instance, int dungeonNumber) : base(instance, dungeonNumber)
    {
        HeadCount = dungeonNumber switch
        {
            4 => 2,
            6 => 3,
            8 => 4,
            _ => 2
        };

        _headHP = new int[HeadCount];
        _headAttached = new bool[HeadCount];

        for (int i = 0; i < HeadCount; i++)
        {
            _headHP[i] = HeadHP;
            _headAttached[i] = true;
        }

        _fireTimer = FireInterval;
    }

    /// <summary>Number of currently severed heads.</summary>
    public int SeveredHeadCount => _severedHeads.Count;

    /// <summary>Number of heads still attached.</summary>
    public int AttachedHeadCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < HeadCount; i++)
                if (_headAttached[i]) count++;
            return count;
        }
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (IsDefeated || !Instance.IsAlive) return;

        // Check if all heads severed -> boss dead
        if (AttachedHeadCount == 0)
        {
            Instance.HP = 0;
            Instance.IsAlive = false;
            OnDefeated();
            return;
        }

        // Attached heads fire at player
        _fireTimer--;
        if (_fireTimer <= 0)
        {
            FireFromHeads(player);
            _fireTimer = FireInterval;
        }

        // Update severed heads (fly randomly and shoot)
        foreach (var head in _severedHeads)
        {
            head.Update(Instance.X, Instance.Y, player, PendingProjectiles);
        }
    }

    /// <summary>
    /// Damage a specific head. When HP reaches 0, head detaches.
    /// </summary>
    public void DamageHead(int headIndex, int damage)
    {
        if (headIndex < 0 || headIndex >= HeadCount) return;
        if (!_headAttached[headIndex]) return;

        _headHP[headIndex] -= damage;
        if (_headHP[headIndex] <= 0)
        {
            _headAttached[headIndex] = false;
            _severedHeads.Add(new SeveredHead(Instance.X, Instance.Y - 16));
        }
    }

    public int GetHeadHP(int index) => (index >= 0 && index < HeadCount) ? _headHP[index] : 0;
    public bool IsHeadAttached(int index) => index >= 0 && index < HeadCount && _headAttached[index];

    private void FireFromHeads(PlayerState player)
    {
        for (int i = 0; i < HeadCount; i++)
        {
            if (!_headAttached[i]) continue;

            PendingProjectiles.Add(new EnemyProjectile
            {
                X = Instance.X + (i * 8) - (HeadCount * 4),
                Y = Instance.Y - 16,
                Speed = 2,
                Damage = 1,
                ProjectileType = "fireball",
                IsActive = true,
                TargetX = player.X,
                TargetY = player.Y
            });
        }
    }

    /// <summary>
    /// Override: body is invulnerable. Only heads can be damaged via DamageHead().
    /// </summary>
    public override bool TakeDamage(int damage, string weaponType)
    {
        return false; // Must target heads specifically
    }
}

/// <summary>
/// A severed Gleeok head that flies independently and shoots fireballs.
/// </summary>
public sealed class SeveredHead
{
    public int X { get; private set; }
    public int Y { get; private set; }
    private int _moveTimer;
    private int _fireTimer;
    private Direction _direction;

    public SeveredHead(int x, int y)
    {
        X = x;
        Y = y;
        _moveTimer = 30;
        _fireTimer = 60;
        _direction = Direction.Right;
    }

    public void Update(int bossX, int bossY, PlayerState player, List<EnemyProjectile> projectiles)
    {
        // Random movement around room
        _moveTimer--;
        if (_moveTimer <= 0)
        {
            _direction = (Direction)(Random.Shared.Next(4) + 1); // Up/Down/Left/Right
            _moveTimer = 20 + Random.Shared.Next(40);
        }

        int speed = 2;
        switch (_direction)
        {
            case Direction.Right: X += speed; break;
            case Direction.Left: X -= speed; break;
            case Direction.Down: Y += speed; break;
            case Direction.Up: Y -= speed; break;
        }

        // Keep in room bounds
        X = Math.Clamp(X, 16, 224);
        Y = Math.Clamp(Y, 16, 160);

        // Fire at player
        _fireTimer--;
        if (_fireTimer <= 0)
        {
            projectiles.Add(new EnemyProjectile
            {
                X = X,
                Y = Y,
                Speed = 2,
                Damage = 1,
                ProjectileType = "fireball",
                IsActive = true,
                TargetX = player.X,
                TargetY = player.Y
            });
            _fireTimer = 60 + Random.Shared.Next(30);
        }
    }
}
