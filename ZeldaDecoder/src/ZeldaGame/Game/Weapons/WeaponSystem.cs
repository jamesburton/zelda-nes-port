using ZeldaGame.Audio;
using ZeldaGame.Engine;
using ZeldaGame.Game.Enemies;
using ZeldaGame.Game.Player;
using ZeldaGame.Game.World;

namespace ZeldaGame.Game.Weapons;

/// <summary>
/// Manages active weapon projectiles. Enforces slot limits per weapon type.
/// Factory methods create correct projectile type. UpdateAll() advances all projectiles
/// and removes inactive ones.
/// </summary>
public sealed class WeaponSystem
{
    /// <summary>Active projectile instances.</summary>
    public List<Projectile> ActiveProjectiles { get; } = new();

    /// <summary>Tracks which screens have had blue candle fire used (screen ID set).</summary>
    private readonly HashSet<int> _blueCandleUsedScreens = new();

    // --- Slot limit helpers ---

    private int CountOfType<T>() where T : Projectile =>
        ActiveProjectiles.Count(p => p is T && p.IsActive);

    // --- Factory methods ---

    /// <summary>
    /// Fires sword beam if player is at full HP and no beam currently active.
    /// </summary>
    public void FireSwordBeam(PlayerState player)
    {
        if (player.HP != player.MaxHP) return;
        if (CountOfType<SwordBeam>() > 0) return;

        int x = player.X;
        int y = player.Y;
        OffsetForDirection(ref x, ref y, player.Facing, 16);

        ActiveProjectiles.Add(new SwordBeam(x, y, player.Facing));
    }

    /// <summary>
    /// Fires boomerang. One at a time.
    /// </summary>
    public void FireBoomerang(PlayerState player, bool isMagical)
    {
        if (CountOfType<Boomerang>() > 0) return;

        int x = player.X;
        int y = player.Y;
        OffsetForDirection(ref x, ref y, player.Facing, 16);

        AudioManager.Instance?.PlaySfx(SfxId.BoomerangThrow);
        ActiveProjectiles.Add(new Boomerang(x, y, player.Facing, isMagical, player.X, player.Y));
    }

    /// <summary>
    /// Fires arrow. One at a time. Caller is responsible for rupee consumption.
    /// </summary>
    public void FireArrow(PlayerState player, bool isSilver)
    {
        if (CountOfType<Arrow>() > 0) return;

        int x = player.X;
        int y = player.Y;
        OffsetForDirection(ref x, ref y, player.Facing, 16);

        AudioManager.Instance?.PlaySfx(SfxId.ArrowFire);
        ActiveProjectiles.Add(new Arrow(x, y, player.Facing, isSilver));
    }

    /// <summary>
    /// Places bomb at player position. Max 2 active.
    /// </summary>
    public void PlaceBomb(PlayerState player)
    {
        if (CountOfType<Bomb>() >= 2) return;

        int x = player.X;
        int y = player.Y;
        OffsetForDirection(ref x, ref y, player.Facing, 16);

        AudioManager.Instance?.PlaySfx(SfxId.BombPlace);
        ActiveProjectiles.Add(new Bomb(x, y));
    }

    /// <summary>
    /// Fires candle flame. One at a time. Blue candle limited to 1 use per screen.
    /// </summary>
    public void FireCandle(PlayerState player, bool isRed, int screenId)
    {
        if (CountOfType<CandleFire>() > 0) return;

        if (!isRed)
        {
            if (_blueCandleUsedScreens.Contains(screenId)) return;
            _blueCandleUsedScreens.Add(screenId);
        }

        int x = player.X;
        int y = player.Y;
        OffsetForDirection(ref x, ref y, player.Facing, 16);

        AudioManager.Instance?.PlaySfx(SfxId.CandleFire);
        ActiveProjectiles.Add(new CandleFire(x, y, player.Facing));
    }

    /// <summary>
    /// Fires wand projectile. One at a time.
    /// </summary>
    public void FireWand(PlayerState player, bool hasBook)
    {
        if (CountOfType<WandProjectile>() > 0) return;

        int x = player.X;
        int y = player.Y;
        OffsetForDirection(ref x, ref y, player.Facing, 16);

        ActiveProjectiles.Add(new WandProjectile(x, y, player.Facing, hasBook));
    }

    /// <summary>
    /// Updates all active projectiles and removes inactive ones.
    /// </summary>
    public void UpdateAll()
    {
        ActiveProjectiles.RemoveAll(p => !p.IsActive);
    }

    /// <summary>
    /// Updates all projectiles for one frame, then cleans up inactive.
    /// </summary>
    public void UpdateAll(List<EnemyInstance> enemies, CollisionMap collision, PlayerState player)
    {
        for (int i = 0; i < ActiveProjectiles.Count; i++)
        {
            var p = ActiveProjectiles[i];
            if (p is Boomerang boom)
                boom.UpdateWithPlayer(enemies, collision, player);
            else
                p.Update(enemies, collision);

            // Handle wand fire spawn
            if (p is WandProjectile wand && wand.SpawnedFire != null)
            {
                ActiveProjectiles.Add(wand.SpawnedFire);
            }
        }

        ActiveProjectiles.RemoveAll(p => !p.IsActive);
    }

    /// <summary>
    /// Resets blue candle screen tracking (call on screen transition).
    /// </summary>
    public void OnScreenChange()
    {
        // Blue candle tracking persists by screen ID, no reset needed
        // This method exists for future screen-transition cleanup
    }

    private static void OffsetForDirection(ref int x, ref int y, Direction dir, int offset)
    {
        switch (dir)
        {
            case Direction.Right: x += offset; break;
            case Direction.Left:  x -= offset; break;
            case Direction.Down:  y += offset; break;
            case Direction.Up:    y -= offset; break;
        }
    }
}
