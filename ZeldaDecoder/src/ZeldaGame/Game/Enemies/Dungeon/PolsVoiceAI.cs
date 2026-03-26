using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Pols Voice AI: Hops around the room (jump movement pattern).
/// High HP (6) against sword attacks but instantly killed by arrows.
/// In TakeDamage, if weapon type is Arrow or SilverArrow, HP is set to 0 immediately.
/// </summary>
public sealed class PolsVoiceAI : EnemyBase
{
    private enum State { Grounded, Jumping }

    private State _state = State.Grounded;
    private int _groundTimer;
    private int _velocityX;
    private int _velocityY;

    public bool IsJumping => _state == State.Jumping;

    public PolsVoiceAI(EnemyInstance instance) : base(instance)
    {
        _groundTimer = 20 + Random.Shared.Next(20);
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        switch (_state)
        {
            case State.Grounded:
                _groundTimer--;
                if (_groundTimer <= 0)
                {
                    StartHop();
                }
                break;

            case State.Jumping:
                UpdateHop();
                break;
        }
    }

    /// <summary>
    /// Handles damage from weapons. Arrows are an instant kill regardless of HP.
    /// Returns true if damage was applied, false if blocked.
    /// </summary>
    public bool TakeDamage(int damage, string weaponType)
    {
        if (weaponType == "Arrow" || weaponType == "SilverArrow")
        {
            // Instant kill from arrows
            Instance.HP = 0;
            Instance.IsAlive = false;
            return true;
        }

        // Normal damage (high HP makes sword attacks slow)
        Instance.HP -= damage;
        if (Instance.HP <= 0)
        {
            Instance.IsAlive = false;
        }
        Instance.HitFlashTimer = 8;
        return true;
    }

    private void StartHop()
    {
        _state = State.Jumping;
        _velocityX = Random.Shared.Next(5) - 2; // -2 to 2
        _velocityY = -4; // Jump up
    }

    private void UpdateHop()
    {
        Instance.X += _velocityX;
        Instance.Y += _velocityY;
        _velocityY++; // Gravity

        // Clamp to room bounds
        Instance.X = Math.Clamp(Instance.X, 16, 224);
        Instance.Y = Math.Clamp(Instance.Y, 16, 144);

        // Land when velocity becomes positive enough (past apex, descending)
        if (_velocityY >= 4)
        {
            _state = State.Grounded;
            _groundTimer = 20 + Random.Shared.Next(20);
            Instance.IsMoving = false;
        }
        else
        {
            Instance.IsMoving = true;
        }
    }
}
