using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Bosses;

/// <summary>
/// Gohma eye states for the vulnerability cycle.
/// </summary>
public enum GohmaEyeState
{
    Closed,
    Opening,
    Open,
    Closing
}

/// <summary>
/// Gohma - Boss of Dungeons 6, 8.
/// Moves side-to-side across room. Eye open/close cycle (~60 frames each).
/// Arrow to open eye = damage. Only arrows can damage.
/// Red Gohma: 1 arrow kills. Blue Gohma: 3 arrows.
/// Eye-closed = immune to arrows too.
/// </summary>
public sealed class GohmaAI : BossBase
{
    private readonly bool _isBlue;

    /// <summary>Current eye state.</summary>
    public GohmaEyeState EyeState { get; private set; } = GohmaEyeState.Closed;

    private int _eyeTimer;
    private const int EyeClosedDuration = 60;
    private const int EyeOpenDuration = 60;
    private const int EyeTransitionDuration = 8;

    private bool _movingLeft = true;

    public GohmaAI(EnemyInstance instance, int dungeonNumber, bool isBlue)
        : base(instance, dungeonNumber)
    {
        _isBlue = isBlue;
        _eyeTimer = EyeClosedDuration;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (IsDefeated || !Instance.IsAlive) return;

        // Horizontal ping-pong
        if (_movingLeft)
        {
            Instance.X -= 1;
            if (Instance.X <= 32) _movingLeft = false;
        }
        else
        {
            Instance.X += 1;
            if (Instance.X >= 208) _movingLeft = true;
        }

        // Eye state machine
        _eyeTimer--;
        if (_eyeTimer <= 0)
        {
            EyeState = EyeState switch
            {
                GohmaEyeState.Closed => GohmaEyeState.Opening,
                GohmaEyeState.Opening => GohmaEyeState.Open,
                GohmaEyeState.Open => GohmaEyeState.Closing,
                GohmaEyeState.Closing => GohmaEyeState.Closed,
                _ => GohmaEyeState.Closed
            };

            _eyeTimer = EyeState switch
            {
                GohmaEyeState.Closed => EyeClosedDuration,
                GohmaEyeState.Opening => EyeTransitionDuration,
                GohmaEyeState.Open => EyeOpenDuration,
                GohmaEyeState.Closing => EyeTransitionDuration,
                _ => EyeClosedDuration
            };
        }
    }

    /// <summary>
    /// Force eye state for testing.
    /// </summary>
    public void ForceEyeState(GohmaEyeState state)
    {
        EyeState = state;
    }

    /// <summary>
    /// Override: Only arrows damage Gohma, and only when eye is open.
    /// </summary>
    public override bool TakeDamage(int damage, string weaponType)
    {
        if (IsDefeated) return false;

        // Only arrows can damage
        if (weaponType != "Arrow" && weaponType != "SilverArrow")
            return false;

        // Only when eye is open
        if (EyeState != GohmaEyeState.Open)
            return false;

        // Arrow always does 1 damage to Gohma (regardless of arrow type)
        Instance.HP -= 1;
        Instance.HitFlashTimer = 8;

        if (Instance.HP <= 0)
        {
            Instance.HP = 0;
            Instance.IsAlive = false;
            OnDefeated();
        }

        return true;
    }
}
