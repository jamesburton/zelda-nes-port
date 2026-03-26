using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Overworld;

/// <summary>
/// Zora AI: Appears from water, fires fireball at player position, submerges.
/// Invulnerable while submerged. Only spawns on water tiles.
/// State machine: Hidden -> Surfacing -> Attack -> Submerging -> repeat.
/// </summary>
public sealed class ZoraAI : EnemyBase
{
    private enum State { Hidden, Surfacing, Attack, Submerging }

    private const int HiddenDuration = 180;
    private const int SurfaceDuration = 16;
    private const int AttackDuration = 32;
    private const int SubmergeDuration = 16;

    private State _state = State.Hidden;
    private int _stateTimer;
    private bool _firedThisCycle;

    public bool IsSubmerged => _state == State.Hidden || _state == State.Submerging;

    public ZoraAI(EnemyInstance instance) : base(instance)
    {
        _stateTimer = HiddenDuration;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        _stateTimer--;

        switch (_state)
        {
            case State.Hidden:
                if (_stateTimer <= 0)
                {
                    _state = State.Surfacing;
                    _stateTimer = SurfaceDuration;
                    _firedThisCycle = false;
                }
                break;

            case State.Surfacing:
                if (_stateTimer <= 0)
                {
                    _state = State.Attack;
                    _stateTimer = AttackDuration;
                }
                break;

            case State.Attack:
                if (!_firedThisCycle)
                {
                    // Fire fireball toward player position (homing)
                    PendingProjectiles.Add(new EnemyProjectile
                    {
                        X = Instance.X,
                        Y = Instance.Y,
                        Direction = Direction.None,
                        Speed = 2,
                        Damage = 1,
                        ProjectileType = "fireball",
                        TargetX = player.X,
                        TargetY = player.Y,
                        IsActive = true
                    });
                    _firedThisCycle = true;
                }

                if (_stateTimer <= 0)
                {
                    _state = State.Submerging;
                    _stateTimer = SubmergeDuration;
                }
                break;

            case State.Submerging:
                if (_stateTimer <= 0)
                {
                    _state = State.Hidden;
                    _stateTimer = HiddenDuration;
                }
                break;
        }
    }
}
