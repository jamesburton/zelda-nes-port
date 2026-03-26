using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Enemies.Dungeon;

/// <summary>
/// Bubble AI: Bounces diagonally off walls. Cannot be killed (ImmunityFlags=0xFF).
/// On contact with player, disables player's sword for ~256 frames.
/// Red bubble disables sword, blue bubble re-enables it (in later dungeons).
/// </summary>
public sealed class BubbleAI : EnemyBase
{
    private int _dx;
    private int _dy;
    private readonly bool _isBlue;

    private const int SwordDisableDuration = 256;
    private const int ContactDistance = 12;

    /// <summary>True if this is a blue bubble (re-enables sword instead of disabling).</summary>
    public bool IsBlue => _isBlue;

    public BubbleAI(EnemyInstance instance, bool isBlue = false) : base(instance)
    {
        _isBlue = isBlue;
        _dx = Random.Shared.Next(2) == 0 ? -2 : 2;
        _dy = Random.Shared.Next(2) == 0 ? -2 : 2;
        // Bubbles are invulnerable
        instance.ImmunityFlags = 0xFF;
        instance.HP = 0;
        instance.ContactDamage = 0;
    }

    public override void Update(PlayerState player, CollisionMap collision)
    {
        // Diagonal bounce movement
        int newX = Instance.X + _dx;
        int newY = Instance.Y + _dy;

        // Bounce off room walls
        if (newX < 16 || newX > 224)
        {
            _dx = -_dx;
            newX = Instance.X + _dx;
        }
        if (newY < 16 || newY > 144)
        {
            _dy = -_dy;
            newY = Instance.Y + _dy;
        }

        Instance.X = Math.Clamp(newX, 16, 224);
        Instance.Y = Math.Clamp(newY, 16, 144);
        Instance.IsMoving = true;

        // Check contact with player
        int dx = Math.Abs(player.X - Instance.X);
        int dy = Math.Abs(player.Y - Instance.Y);
        if (dx < ContactDistance && dy < ContactDistance && player.InvincibilityTimer <= 0)
        {
            if (_isBlue)
            {
                // Blue bubble re-enables sword
                player.SwordDisabledTimer = 0;
            }
            else
            {
                // Red bubble disables sword
                player.SwordDisabledTimer = SwordDisableDuration;
            }
            player.InvincibilityTimer = 16; // Brief invincibility to avoid repeated triggers
        }

        // Animation
        Instance.AnimationTimer++;
        if (Instance.AnimationTimer >= 4)
        {
            Instance.AnimationTimer = 0;
            Instance.AnimationFrame = (Instance.AnimationFrame + 1) % 2;
        }
    }
}
