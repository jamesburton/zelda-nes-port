using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>
/// Leever AI: Cycles between underground (invulnerable) and surface (vulnerable).
/// Moves toward player while surfaced. Red=slower, Blue=faster.
/// State machine: Underground -> Emerging -> Surface -> Submerging -> repeat.
/// </summary>
public sealed class LeeverAI : EnemyBase
{
    private enum State { Underground, Emerging, Surface, Submerging }

    private const int UndergroundDuration = 120;
    private const int EmergeDuration = 16;
    private const int SurfaceDuration = 180;
    private const int SubmergeDuration = 16;

    private State _state = State.Underground;
    private int _stateTimer;

    public bool IsSurfaced => _state == State.Surface || _state == State.Emerging;
    public bool IsInvulnerable => _state == State.Underground || _state == State.Submerging;

    public LeeverAI(EnemyInstance instance, bool isBlue) : base(instance)
    {
        _stateTimer = UndergroundDuration;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        _stateTimer--;

        switch (_state)
        {
            case State.Underground:
                if (_stateTimer <= 0) TransitionTo(State.Emerging, EmergeDuration);
                break;

            case State.Emerging:
                if (_stateTimer <= 0) TransitionTo(State.Surface, SurfaceDuration);
                break;

            case State.Surface:
                ChasePlayer(player, collision);
                if (_stateTimer <= 0) TransitionTo(State.Submerging, SubmergeDuration);
                break;

            case State.Submerging:
                if (_stateTimer <= 0) TransitionTo(State.Underground, UndergroundDuration);
                break;
        }
    }

    private void TransitionTo(State newState, int duration)
    {
        _state = newState;
        _stateTimer = duration;
    }
}
