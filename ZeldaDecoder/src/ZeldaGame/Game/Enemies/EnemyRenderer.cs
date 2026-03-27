using ZeldaGame.Engine;

namespace ZeldaGame.Game.Enemies;

/// <summary>
/// Renders enemy sprites to the pixel buffer.
/// Handles hit flash visual effect and skip rendering dead enemies.
/// Uses TileLookup for production rendering with NES-accurate sprite tiles.
/// </summary>
public static class EnemyRenderer
{
    public const int HudHeight = 56;
    private const int SpriteSize = 16;
    private const int TileSize = 8;

    /// <summary>
    /// NES sprite tile base offsets per enemy type.
    /// Each enemy is a 2x2 tile sprite (16x16 pixels). The base tile is the top-left;
    /// +1 = top-right, +2 = bottom-left, +3 = bottom-right.
    /// Animation frame 1 adds +4 to the base for the alternate frame.
    /// These are tile indices in the sprite pattern table (Bank 0 Table 1 in the atlas).
    /// TODO: Refine tile IDs from decoder sprite sheet analysis for pixel-perfect accuracy.
    /// </summary>
    private static readonly Dictionary<string, int> EnemySpriteBase = new()
    {
        // Overworld enemies (NES sprite table offsets)
        ["RedOctorok"] = 36,
        ["BlueOctorok"] = 36,     // Same sprite, different palette
        ["RedMoblin"] = 44,
        ["BlueMoblin"] = 44,
        ["RedTektite"] = 52,
        ["BlueTektite"] = 52,
        ["RedLeever"] = 60,
        ["BlueLeever"] = 60,
        ["Zora"] = 68,
        ["RedLynel"] = 76,
        ["BlueLynel"] = 76,
        ["Peahat"] = 84,
        ["Armos"] = 92,
        ["Ghini"] = 100,

        // Dungeon enemies
        ["Stalfos"] = 108,
        ["RedDarknut"] = 116,
        ["BlueDarknut"] = 116,
        ["RedWizzrobe"] = 124,
        ["BlueWizzrobe"] = 124,
        ["RedGoriya"] = 132,
        ["Goriya"] = 132,
        ["BlueGoriya"] = 132,
        ["Gibdo"] = 140,
        ["LikeLike"] = 148,
        ["Keese"] = 156,
        ["Gel"] = 164,
        ["Zol"] = 168,
        ["Rope"] = 172,
        ["Vire"] = 180,
        ["PolsVoice"] = 188,
        ["Wallmaster"] = 196,
        ["Bubble"] = 204,
        ["BlueBubble"] = 204,
        ["Lanmola"] = 212,
        ["Moldorm"] = 220,
    };

    /// <summary>
    /// Enemy types that use a different sprite palette (blue variants use palette offset + 1).
    /// </summary>
    private static readonly HashSet<string> BluePaletteEnemies = new()
    {
        "BlueOctorok", "BlueMoblin", "BlueTektite", "BlueLeever", "BlueLynel",
        "BlueDarknut", "BlueWizzrobe", "BlueGoriya", "BlueBubble"
    };

    /// <summary>
    /// Renders all alive enemies to the pixel buffer using colored rectangles (fallback).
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
    /// Renders enemies using TileLookup for production rendering with NES sprite tiles.
    /// Each enemy type maps to a base sprite tile ID. Sprites are 2x2 tiles (16x16 pixels).
    /// Animation alternates between base frame and base+4 frame.
    /// </summary>
    public static void RenderWithTileLookup(PixelBuffer buffer, List<EnemyInstance> enemies,
        Data.TileLookup tileLookup, int spritePaletteOffset, int spriteTileOffset)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (!enemy.IsAlive) continue;

            // Skip rendering during hit flash on odd frames (blinking effect)
            if (enemy.HitFlashTimer > 0 && (enemy.HitFlashTimer % 2) != 0)
                continue;

            int screenX = enemy.X;
            int screenY = enemy.Y + HudHeight;

            // Look up base sprite tile ID for this enemy type
            if (!EnemySpriteBase.TryGetValue(enemy.TypeId, out int baseTile))
            {
                // Unknown enemy type: fall back to colored rectangle
                RenderPlaceholder(buffer, screenX, screenY,
                    enemy.HitFlashTimer > 0 ? (byte)0xFF : (byte)0xCC,
                    enemy.HitFlashTimer > 0 ? (byte)0xFF : (byte)0x22,
                    enemy.HitFlashTimer > 0 ? (byte)0xFF : (byte)0x22);
                continue;
            }

            // Animation frame offset: frame 0 = baseTile, frame 1 = baseTile + 4
            int animOffset = enemy.AnimationFrame * 4;
            int tileBase = baseTile + animOffset;

            // Select palette: sprite palette offset, blue variants use +1
            int paletteId = spritePaletteOffset;
            if (BluePaletteEnemies.Contains(enemy.TypeId))
                paletteId = spritePaletteOffset + 1;

            // Hit flash: use a bright palette (palette 0 often has white/bright colors)
            if (enemy.HitFlashTimer > 0)
                paletteId = 0;

            // Blit 2x2 tile grid (TL, TR, BL, BR) — offset by spriteTileOffset since sprite tiles start after background tiles
            tileLookup.BlitTile(buffer, tileBase + spriteTileOffset, paletteId, screenX, screenY);
            tileLookup.BlitTile(buffer, tileBase + 1 + spriteTileOffset, paletteId, screenX + TileSize, screenY);
            tileLookup.BlitTile(buffer, tileBase + 2 + spriteTileOffset, paletteId, screenX, screenY + TileSize);
            tileLookup.BlitTile(buffer, tileBase + 3 + spriteTileOffset, paletteId, screenX + TileSize, screenY + TileSize);
        }
    }

    /// <summary>
    /// Renders a 16x16 colored rectangle as a fallback for unknown enemy types.
    /// </summary>
    private static void RenderPlaceholder(PixelBuffer buffer, int screenX, int screenY,
        byte r, byte g, byte b)
    {
        for (int py = 0; py < SpriteSize; py++)
        {
            for (int px = 0; px < SpriteSize; px++)
            {
                buffer.SetPixel(screenX + px, screenY + py, r, g, b, 0xFF);
            }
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
