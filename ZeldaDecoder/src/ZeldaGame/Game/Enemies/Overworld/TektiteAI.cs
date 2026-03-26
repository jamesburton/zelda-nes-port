using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>
/// Tektite AI: Jumps in random parabolic arcs (no grid alignment).
/// Lands briefly, then jumps again. Red=slower, Blue=faster arcs.
/// State machine: Grounded (brief pause) -> Jumping (parabolic arc).
/// </summary>
public sealed class TektiteAI : EnemyBase
{
    private enum State { Grounded, Jumping }

    private State _state = State.Grounded;
    private int _groundTimer;
    private int _velocityX;
    private int _velocityY;
    private readonly int _jumpStrength;
    private readonly int _maxHorizontalSpeed;

    public bool IsJumping => _state == State.Jumping;

    public TektiteAI(EnemyInstance instance, bool isBlue) : base(instance)
    {
        _groundTimer = 16 + Random.Shared.Next(16);
        _jumpStrength = isBlue ? 5 : 3;
        _maxHorizontalSpeed = isBlue ? 3 : 2;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        switch (_state)
        {
            case State.Grounded:
                _groundTimer--;
                if (_groundTimer <= 0)
                {
                    StartJump();
                }
                break;

            case State.Jumping:
                UpdateJump(collision);
                break;
        }
    }

    private void StartJump()
    {
        _state = State.Jumping;
        _velocityX = Random.Shared.Next(_maxHorizontalSpeed * 2 + 1) - _maxHorizontalSpeed;
        _velocityY = -_jumpStrength;
    }

    private void UpdateJump(CollisionMap collision)
    {
        // Parabolic arc: gravity pulls down
        Instance.X += _velocityX;
        Instance.Y += _velocityY;
        _velocityY++; // Gravity

        // Clamp to screen bounds
        Instance.X = Math.Clamp(Instance.X, 0, 240);
        Instance.Y = Math.Clamp(Instance.Y, 0, 160);

        // Land when falling and Y exceeds a reasonable ground level
        // or when velocityY has become sufficiently positive (past apex and descending)
        if (_velocityY > _jumpStrength)
        {
            _state = State.Grounded;
            _groundTimer = 16 + Random.Shared.Next(16);
            Instance.IsMoving = false;
        }
        else
        {
            Instance.IsMoving = true;
        }
    }
}
