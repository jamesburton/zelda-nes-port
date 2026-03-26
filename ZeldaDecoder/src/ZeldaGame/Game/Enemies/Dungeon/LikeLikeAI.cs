using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Like Like AI: Moves toward player. On contact, "swallows" player -- locks player in place
/// and starts a timer. If timer expires (~180 frames), removes player's magic shield.
/// Player can escape by taking damage or mashing.
/// </summary>
public sealed class LikeLikeAI : EnemyBase
{
    private const int SwallowDuration = 180; // ~3 seconds at 60fps
    private const int ContactDistance = 12;
    private int _swallowTimer;

    /// <summary>True when the Like Like has engulfed the player.</summary>
    public bool HasSwallowedPlayer { get; private set; }

    public LikeLikeAI(EnemyInstance instance) : base(instance)
    {
        instance.ObjectTimer = 32;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        if (HasSwallowedPlayer)
        {
            UpdateSwallowed(player);
            return;
        }

        // Move toward player
        ChasePlayer(player, collision);

        // Check for contact
        int dx = Math.Abs(player.X - Instance.X);
        int dy = Math.Abs(player.Y - Instance.Y);
        if (dx < ContactDistance && dy < ContactDistance)
        {
            HasSwallowedPlayer = true;
            _swallowTimer = SwallowDuration;
        }
    }

    private void UpdateSwallowed(PlayerState player)
    {
        // Lock player position to Like Like position
        player.X = Instance.X;
        player.Y = Instance.Y;

        _swallowTimer--;

        // If player takes damage from another source, they escape
        if (player.InvincibilityTimer > 0)
        {
            HasSwallowedPlayer = false;
            return;
        }

        // Timer expired -- steal magic shield
        if (_swallowTimer <= 0)
        {
            player.Inventory.HasMagicShield = false;
            HasSwallowedPlayer = false;
        }
    }
}
