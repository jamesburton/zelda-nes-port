using ZeldaGame.Engine;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Wallmaster AI: Hidden in wall edges, emerges when player is near.
/// On contact, does not deal damage -- instead teleports player to dungeon entrance.
/// Only appears from room edges.
/// </summary>
public sealed class WallmasterAI : EnemyBase
{
    private enum State { Hidden, Emerging, Active, Retreating }

    private State _state = State.Hidden;
    private int _stateTimer;
    private int _spawnX;
    private int _spawnY;

    private const int EmergeDuration = 16;
    private const int ActiveDuration = 120;
    private const int GrabDistance = 12;

    /// <summary>True when the Wallmaster is visible and can interact with the player.</summary>
    public bool IsVisible => _state == State.Emerging || _state == State.Active;

    /// <summary>True when Wallmaster has grabbed the player (triggers dungeon entrance teleport).</summary>
    public bool HasGrabbedPlayer { get; private set; }

    /// <summary>
    /// Callback invoked when the Wallmaster grabs the player.
    /// DungeonMap should handle teleporting player to entrance.
    /// </summary>
    public Action? OnGrabPlayer { get; set; }

    public WallmasterAI(EnemyInstance instance) : base(instance)
    {
        _spawnX = instance.X;
        _spawnY = instance.Y;
        _stateTimer = 60 + Random.Shared.Next(60);
        // Set invulnerable while hidden
        instance.ImmunityFlags = 0xFF;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        switch (_state)
        {
            case State.Hidden:
                _stateTimer--;
                if (_stateTimer <= 0 && IsPlayerNearEdge(player))
                {
                    StartEmerge(player);
                }
                break;

            case State.Emerging:
                _stateTimer--;
                if (_stateTimer <= 0)
                {
                    _state = State.Active;
                    _stateTimer = ActiveDuration;
                    // Become vulnerable
                    var stat = EnemyStats.Get(Instance.TypeId);
                    Instance.ImmunityFlags = stat.ImmunityFlags;
                }
                break;

            case State.Active:
                _stateTimer--;
                ChasePlayer(player, collision);

                // Check grab
                int dx = Math.Abs(player.X - Instance.X);
                int dy = Math.Abs(player.Y - Instance.Y);
                if (dx < GrabDistance && dy < GrabDistance)
                {
                    HasGrabbedPlayer = true;
                    OnGrabPlayer?.Invoke();
                    _state = State.Retreating;
                    _stateTimer = 30;
                }

                if (_stateTimer <= 0)
                {
                    Retreat();
                }
                break;

            case State.Retreating:
                _stateTimer--;
                if (_stateTimer <= 0)
                {
                    _state = State.Hidden;
                    _stateTimer = 120 + Random.Shared.Next(60);
                    Instance.X = _spawnX;
                    Instance.Y = _spawnY;
                    Instance.ImmunityFlags = 0xFF;
                    HasGrabbedPlayer = false;
                }
                break;
        }
    }

    private bool IsPlayerNearEdge(PlayerState player)
    {
        // Player near room edges (within 32px of any edge)
        return player.X < 32 || player.X > 208 || player.Y < 32 || player.Y > 128;
    }

    private void StartEmerge(PlayerState player)
    {
        _state = State.Emerging;
        _stateTimer = EmergeDuration;

        // Position at nearest edge to player
        if (player.X < 64)
            Instance.X = 8;
        else if (player.X > 192)
            Instance.X = 240;
        else
            Instance.X = player.X;

        if (player.Y < 64)
            Instance.Y = 8;
        else
            Instance.Y = player.Y;
    }

    private void Retreat()
    {
        _state = State.Retreating;
        _stateTimer = 30;
    }
}
