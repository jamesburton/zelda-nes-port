using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Wizzrobe AI: Blue teleports every ~120 frames, fires beam while visible.
/// Red moves in a pattern, phases in/out (invulnerable while phasing).
/// Both fire magic beam projectiles toward the player.
/// </summary>
public sealed class WizzrobeAI : EnemyBase
{
    private enum State { Visible, Invisible, Phasing }

    private readonly bool _isBlue;
    private State _state;
    private int _stateTimer;
    private int _shotTimer;

    private const int VisibleDuration = 60;
    private const int InvisibleDuration = 60;
    private const int ShotCooldown = 30;

    /// <summary>True when the Wizzrobe is visible and can be hit.</summary>
    public bool IsVisible => _state == State.Visible;

    /// <summary>True when the Wizzrobe cannot be damaged.</summary>
    public bool IsInvulnerable => _state != State.Visible;

    public WizzrobeAI(EnemyInstance instance, bool isBlue) : base(instance)
    {
        _isBlue = isBlue;
        _state = State.Visible;
        _stateTimer = VisibleDuration;
        _shotTimer = ShotCooldown;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        _stateTimer--;

        switch (_state)
        {
            case State.Visible:
                if (_isBlue)
                {
                    // Blue Wizzrobe stays still while visible, fires beam
                    _shotTimer--;
                    if (_shotTimer <= 0)
                    {
                        FireBeamAtPlayer(player);
                        _shotTimer = ShotCooldown;
                    }
                }
                else
                {
                    // Red Wizzrobe moves in a pattern while visible
                    Wander(collision, directionInterval: 16);
                    _shotTimer--;
                    if (_shotTimer <= 0)
                    {
                        FireBeamAtPlayer(player);
                        _shotTimer = ShotCooldown;
                    }
                }

                if (_stateTimer <= 0)
                {
                    _state = State.Invisible;
                    _stateTimer = InvisibleDuration;
                    // Set immunity while invisible
                    Instance.ImmunityFlags = 0xFF;
                }
                break;

            case State.Invisible:
                if (_stateTimer <= 0)
                {
                    // Teleport to random position
                    if (_isBlue)
                    {
                        Instance.X = 32 + Random.Shared.Next(192);
                        Instance.Y = 32 + Random.Shared.Next(128);
                    }

                    _state = State.Visible;
                    _stateTimer = VisibleDuration;
                    _shotTimer = ShotCooldown / 2; // Fire soon after appearing
                    // Restore original immunity
                    var stat = EnemyStats.Get(Instance.TypeId);
                    Instance.ImmunityFlags = stat.ImmunityFlags;
                }
                break;
        }
    }

    private void FireBeamAtPlayer(PlayerState player)
    {
        int dx = player.X - Instance.X;
        int dy = player.Y - Instance.Y;

        Direction dir;
        if (Math.Abs(dx) >= Math.Abs(dy))
            dir = dx >= 0 ? Direction.Right : Direction.Left;
        else
            dir = dy >= 0 ? Direction.Down : Direction.Up;

        FireProjectile(dir, 3, damage: 1, projectileType: "beam");
    }
}
