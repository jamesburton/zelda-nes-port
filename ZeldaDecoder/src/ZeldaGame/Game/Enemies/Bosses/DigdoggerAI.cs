using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Digdogger - Boss of Dungeons 5, 7.
/// Invulnerable bouncing ball until Recorder item is used.
/// Recorder shrinks it, then it splits into 1 or 3 mini-Digdoggers.
/// Minis are vulnerable to sword and bombs.
/// </summary>
public sealed class DigdoggerAI : BossBase
{
    /// <summary>Number of minis to spawn when split.</summary>
    private readonly int _splitCount;

    /// <summary>Whether the Digdogger has split into minis.</summary>
    public bool HasSplit { get; private set; }

    /// <summary>Mini-Digdogger instances spawned after split.</summary>
    public List<MiniDigdogger> MiniDigdoggers { get; } = new();

    // Bouncing movement
    private int _dx = 1;
    private int _dy = 1;

    public DigdoggerAI(EnemyInstance instance, int dungeonNumber, int splitCount = 1)
        : base(instance, dungeonNumber)
    {
        _splitCount = splitCount;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (IsDefeated || !Instance.IsAlive) return;

        if (HasSplit)
        {
            // Update minis
            bool anyAlive = false;
            foreach (var mini in MiniDigdoggers)
            {
                if (mini.IsAlive)
                {
                    mini.Update();
                    anyAlive = true;
                }
            }

            // All minis dead -> boss dead
            if (!anyAlive)
            {
                Instance.HP = 0;
                Instance.IsAlive = false;
                OnDefeated();
            }
            return;
        }

        // Before split: bounce off walls diagonally
        Instance.X += _dx;
        Instance.Y += _dy;

        // Bounce off room boundaries
        if (Instance.X <= 16 || Instance.X >= 224) _dx = -_dx;
        if (Instance.Y <= 16 || Instance.Y >= 160) _dy = -_dy;
    }

    /// <summary>
    /// Called when the Recorder item is played. Causes shrink and split.
    /// </summary>
    public void OnRecorderPlayed()
    {
        if (HasSplit) return;

        HasSplit = true;

        // Spawn mini-Digdoggers at current position
        for (int i = 0; i < _splitCount; i++)
        {
            int offsetX = (i - _splitCount / 2) * 20;
            MiniDigdoggers.Add(new MiniDigdogger(
                Instance.X + offsetX,
                Instance.Y,
                hp: 4 // Each mini takes multiple sword hits or 2 bomb hits
            ));
        }

        // Main body becomes inactive (replaced by minis)
        Instance.HP = 1; // Keep alive for tracking
    }

    /// <summary>
    /// Override: Digdogger is invulnerable before Recorder. After split, minis take damage directly.
    /// </summary>
    public override bool TakeDamage(int damage, string weaponType)
    {
        if (IsDefeated) return false;

        // Before split: immune to everything
        if (!HasSplit) return false;

        // After split: main body doesn't take damage, minis do
        return false;
    }
}

/// <summary>
/// Mini-Digdogger spawned after the Recorder splits the main Digdogger.
/// Vulnerable to sword and bombs. Bounces around room.
/// </summary>
public sealed class MiniDigdogger
{
    public int X { get; private set; }
    public int Y { get; private set; }
    public int HP { get; set; }
    public bool IsAlive { get; set; } = true;

    private int _dx;
    private int _dy;

    public MiniDigdogger(int x, int y, int hp)
    {
        X = x;
        Y = y;
        HP = hp;
        _dx = Random.Shared.Next(2) == 0 ? 1 : -1;
        _dy = Random.Shared.Next(2) == 0 ? 1 : -1;
    }

    public void Update()
    {
        if (!IsAlive) return;

        // Bounce movement
        X += _dx * 2;
        Y += _dy * 2;

        if (X <= 16 || X >= 224) _dx = -_dx;
        if (Y <= 16 || Y >= 160) _dy = -_dy;
    }

    public bool TakeDamage(int damage)
    {
        if (!IsAlive) return false;
        HP -= damage;
        if (HP <= 0)
        {
            HP = 0;
            IsAlive = false;
        }
        return true;
    }
}
