using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>
/// Peahat AI: Flies in circular/random pattern. Invulnerable while flying.
/// Briefly lands (vulnerable). ImmunityFlags set during flight.
/// </summary>
public sealed class PeahatAI : EnemyBase
{
    private enum State { Flying, Landing, Grounded, TakingOff }

    private const int FlyDuration = 180;
    private const int LandDuration = 16;
    private const int GroundDuration = 60;
    private const int TakeoffDuration = 16;

    private State _state = State.Flying;
    private int _stateTimer;
    private int _angle; // For circular movement (degrees)

    public bool IsFlying => _state == State.Flying || _state == State.TakingOff;

    public PeahatAI(EnemyInstance instance) : base(instance)
    {
        _stateTimer = FlyDuration;
        instance.ImmunityFlags = 0xFF; // Invulnerable while flying
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        _stateTimer--;

        switch (_state)
        {
            case State.Flying:
                FlyCircular();
                Instance.ImmunityFlags = 0xFF;
                if (_stateTimer <= 0)
                {
                    _state = State.Landing;
                    _stateTimer = LandDuration;
                }
                break;

            case State.Landing:
                Instance.ImmunityFlags = 0xFF;
                if (_stateTimer <= 0)
                {
                    _state = State.Grounded;
                    _stateTimer = GroundDuration;
                    Instance.ImmunityFlags = 0; // Vulnerable when grounded
                }
                break;

            case State.Grounded:
                Instance.IsMoving = false;
                if (_stateTimer <= 0)
                {
                    _state = State.TakingOff;
                    _stateTimer = TakeoffDuration;
                }
                break;

            case State.TakingOff:
                Instance.ImmunityFlags = 0xFF;
                if (_stateTimer <= 0)
                {
                    _state = State.Flying;
                    _stateTimer = FlyDuration;
                }
                break;
        }
    }

    private void FlyCircular()
    {
        _angle = (_angle + 3) % 360;
        double rad = _angle * Math.PI / 180.0;
        int dx = (int)(Math.Cos(rad) * 2);
        int dy = (int)(Math.Sin(rad) * 2);

        int newX = Math.Clamp(Instance.X + dx, 0, 240);
        int newY = Math.Clamp(Instance.Y + dy, 0, 160);
        Instance.X = newX;
        Instance.Y = newY;
        Instance.IsMoving = true;
    }
}
