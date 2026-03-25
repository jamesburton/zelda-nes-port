using ZeldaGame.Engine;

namespace ZeldaGame.Game.Enemies;

/// <summary>
/// Renders enemy sprites to the pixel buffer.
/// Handles hit flash visual effect and skip rendering dead enemies.
/// </summary>
public static class EnemyRenderer
{
    public const int HudHeight = 56;
    private const int SpriteSize = 16;

    /// <summary>
    /// Renders all alive enemies to the pixel buffer.
    /// During HitFlashTimer > 0, renders with white flash.
    /// Dead enemies are skipped.
    /// </summary>
    public static void Render(PixelBuffer buffer, List<EnemyInstance> enemies)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (!enemy.IsAlive) continue;

            int screenX = enemy.X;
            int screenY = enemy.Y + HudHeight;

            // Determine color based on hit flash
            byte r, g, b;
            if (enemy.HitFlashTimer > 0)
            {
                // White flash during hit
                r = 0xFF; g = 0xFF; b = 0xFF;
            }
            else
            {
                // Red placeholder for enemies
                r = 0xCC; g = 0x22; b = 0x22;
            }

            // Render 16x16 placeholder sprite
            for (int py = 0; py < SpriteSize; py++)
            {
                for (int px = 0; px < SpriteSize; px++)
                {
                    buffer.SetPixel(screenX + px, screenY + py, r, g, b, 0xFF);
                }
            }
        }
    }

    /// <summary>
    /// Renders enemies using TileLookup for production rendering.
    /// </summary>
    public static void RenderWithTileLookup(PixelBuffer buffer, List<EnemyInstance> enemies,
        Data.TileLookup tileLookup, int paletteId)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (!enemy.IsAlive) continue;

            int screenX = enemy.X;
            int screenY = enemy.Y + HudHeight;

            // TODO: Use actual sprite tile IDs from enemy.SpriteId
            // For now, render placeholder
            Render(buffer, new List<EnemyInstance> { enemy });
        }
    }

    /// <summary>
    /// Updates enemy visual timers (hit flash countdown).
    /// Call once per frame.
    /// </summary>
    public static void UpdateTimers(List<EnemyInstance> enemies)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy.HitFlashTimer > 0)
            {
                enemy.HitFlashTimer--;
            }
        }
    }
}
