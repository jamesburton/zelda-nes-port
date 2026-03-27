using ZeldaGame.Engine;

namespace ZeldaGame.Game.Player;

/// <summary>
/// Renders Link's 16x16 sprite to the pixel buffer.
/// Handles direction-specific sprites, walking animation, sword attack, and invincibility flashing.
/// Link is composed of 4 8x8 tiles arranged in a 2x2 grid.
/// </summary>
public sealed class PlayerRenderer
{
    public const int HudHeight = 56;
    private const int TileSize = 8;
    private const int SpriteSize = 16; // 2x2 tiles

    // Sprite frame indices for Link (each frame is 4 tile IDs for the 2x2 sprite)
    // Layout: [direction][animFrame] = SpriteFrame
    // Directions: Down=0, Up=1, Left=2, Right=3
    // AnimFrames: 0=idle/walk0, 1=walk1
    // Attack frames: direction + attack offset

    /// <summary>
    /// Sprite frame definitions. Each frame has 4 tile IDs (TL, TR, BL, BR)
    /// and a horizontal flip flag (for left/right mirroring).
    /// </summary>
    private static readonly SpriteFrame[] Frames = new SpriteFrame[]
    {
        // 0: Down idle/walk0
        new(0, 1, 2, 3, false),
        // 1: Down walk1
        new(4, 5, 6, 7, false),
        // 2: Up idle/walk0
        new(8, 9, 10, 11, false),
        // 3: Up walk1
        new(12, 13, 14, 15, false),
        // 4: Left idle/walk0 (base sprite, no flip)
        new(16, 17, 18, 19, false),
        // 5: Left walk1
        new(20, 21, 22, 23, false),
        // 6: Right idle/walk0 (horizontally flipped left sprite)
        new(16, 17, 18, 19, true),
        // 7: Right walk1
        new(20, 21, 22, 23, true),
        // 8: Down attack
        new(24, 25, 26, 27, false),
        // 9: Up attack
        new(28, 29, 30, 31, false),
        // 10: Left attack
        new(32, 33, 34, 35, false),
        // 11: Right attack (flipped left attack)
        new(32, 33, 34, 35, true),
    };

    // Test tile data (used when TileLookup is not available)
    private byte[]? _testTile;

    /// <summary>
    /// Gets the sprite frame index for the given direction, animation state, and combat state.
    /// Used by tests to verify correct frame selection.
    /// </summary>
    public int GetSpriteFrameIndex(Direction direction, int animFrame, bool isMoving, bool isAttacking = false)
    {
        if (isAttacking)
        {
            return direction switch
            {
                Direction.Down => 8,
                Direction.Up => 9,
                Direction.Left => 10,
                Direction.Right => 11,
                _ => 8
            };
        }

        int dirBase = direction switch
        {
            Direction.Down => 0,
            Direction.Up => 2,
            Direction.Left => 4,
            Direction.Right => 6,
            _ => 0
        };

        // Walking uses alternating frames; idle uses frame 0
        return isMoving ? dirBase + animFrame : dirBase;
    }

    /// <summary>
    /// Sets test tile data for unit testing without TileLookup dependency.
    /// </summary>
    public void SetTestTiles(byte[] tileRgba)
    {
        _testTile = tileRgba;
    }

    /// <summary>
    /// Renders the player sprite to the pixel buffer.
    /// Position is offset by HUD height for screen coordinates.
    /// </summary>
    public void Render(PixelBuffer buffer, PlayerState player)
    {
        // Invincibility flash: skip render on odd timer values
        if (player.InvincibilityTimer > 0 && (player.InvincibilityTimer % 2) != 0)
            return;

        int screenX = player.X;
        int screenY = player.Y + HudHeight;

        int frameIdx = GetSpriteFrameIndex(player.Facing, player.AnimationFrame, player.IsMoving, player.IsAttacking);
        var frame = Frames[frameIdx];

        // Render 2x2 tile grid
        if (_testTile != null)
        {
            // Test mode: use the same tile for all 4 positions
            RenderTestTiles(buffer, screenX, screenY, frame.FlipH);
        }
        else
        {
            // Production mode would use TileLookup here
            // For now, render placeholder colored rectangles
            RenderPlaceholder(buffer, screenX, screenY);
        }
    }

    /// <summary>
    /// Renders the player sprite using TileLookup for production rendering.
    /// Called from the main game render pipeline.
    /// </summary>
    public void RenderWithTileLookup(PixelBuffer buffer, PlayerState player, Data.TileLookup tileLookup, int paletteId, int spriteTileOffset)
    {
        if (player.InvincibilityTimer > 0 && (player.InvincibilityTimer % 2) != 0)
            return;

        int screenX = player.X;
        int screenY = player.Y + HudHeight;

        int frameIdx = GetSpriteFrameIndex(player.Facing, player.AnimationFrame, player.IsMoving, player.IsAttacking);
        var frame = Frames[frameIdx];

        if (frame.FlipH)
        {
            // Flipped: swap left/right tiles and use flipped blit
            var tlPixels = tileLookup.GetTilePixels(frame.TR + spriteTileOffset, paletteId);
            var trPixels = tileLookup.GetTilePixels(frame.TL + spriteTileOffset, paletteId);
            var blPixels = tileLookup.GetTilePixels(frame.BR + spriteTileOffset, paletteId);
            var brPixels = tileLookup.GetTilePixels(frame.BL + spriteTileOffset, paletteId);

            SpriteRenderer.BlitTileFlippedH(buffer, tlPixels, screenX, screenY);
            SpriteRenderer.BlitTileFlippedH(buffer, trPixels, screenX + TileSize, screenY);
            SpriteRenderer.BlitTileFlippedH(buffer, blPixels, screenX, screenY + TileSize);
            SpriteRenderer.BlitTileFlippedH(buffer, brPixels, screenX + TileSize, screenY + TileSize);
        }
        else
        {
            var tlPixels = tileLookup.GetTilePixels(frame.TL + spriteTileOffset, paletteId);
            var trPixels = tileLookup.GetTilePixels(frame.TR + spriteTileOffset, paletteId);
            var blPixels = tileLookup.GetTilePixels(frame.BL + spriteTileOffset, paletteId);
            var brPixels = tileLookup.GetTilePixels(frame.BR + spriteTileOffset, paletteId);

            SpriteRenderer.BlitTile(buffer, tlPixels, screenX, screenY);
            SpriteRenderer.BlitTile(buffer, trPixels, screenX + TileSize, screenY);
            SpriteRenderer.BlitTile(buffer, blPixels, screenX, screenY + TileSize);
            SpriteRenderer.BlitTile(buffer, brPixels, screenX + TileSize, screenY + TileSize);
        }

        // Render sword during attack
        if (player.IsAttacking)
        {
            RenderSword(buffer, player, tileLookup, paletteId, spriteTileOffset, screenX, screenY);
        }
    }

    private void RenderSword(PixelBuffer buffer, PlayerState player, Data.TileLookup tileLookup, int paletteId, int spriteTileOffset, int screenX, int screenY)
    {
        // Sword extends one tile (16px) in the facing direction
        int swordX = screenX, swordY = screenY;
        switch (player.Facing)
        {
            case Direction.Up:    swordX += 4; swordY -= SpriteSize; break;
            case Direction.Down:  swordX += 4; swordY += SpriteSize; break;
            case Direction.Left:  swordX -= SpriteSize; swordY += 4; break;
            case Direction.Right: swordX += SpriteSize; swordY += 4; break;
        }

        // Sword tile IDs (placeholder -- actual IDs depend on sprite sheet layout)
        // Use tile IDs 36-39 for sword sprites (TL, TR, BL, BR)
        const int swordTileBase = 36;
        var stl = tileLookup.GetTilePixels(swordTileBase + spriteTileOffset, paletteId);
        var str = tileLookup.GetTilePixels(swordTileBase + 1 + spriteTileOffset, paletteId);
        var sbl = tileLookup.GetTilePixels(swordTileBase + 2 + spriteTileOffset, paletteId);
        var sbr = tileLookup.GetTilePixels(swordTileBase + 3 + spriteTileOffset, paletteId);

        SpriteRenderer.BlitTile(buffer, stl, swordX, swordY);
        SpriteRenderer.BlitTile(buffer, str, swordX + TileSize, swordY);
        SpriteRenderer.BlitTile(buffer, sbl, swordX, swordY + TileSize);
        SpriteRenderer.BlitTile(buffer, sbr, swordX + TileSize, swordY + TileSize);
    }

    private void RenderTestTiles(PixelBuffer buffer, int screenX, int screenY, bool flipH)
    {
        if (_testTile == null) return;

        if (flipH)
        {
            SpriteRenderer.BlitTileFlippedH(buffer, _testTile, screenX, screenY);
            SpriteRenderer.BlitTileFlippedH(buffer, _testTile, screenX + TileSize, screenY);
            SpriteRenderer.BlitTileFlippedH(buffer, _testTile, screenX, screenY + TileSize);
            SpriteRenderer.BlitTileFlippedH(buffer, _testTile, screenX + TileSize, screenY + TileSize);
        }
        else
        {
            SpriteRenderer.BlitTile(buffer, _testTile, screenX, screenY);
            SpriteRenderer.BlitTile(buffer, _testTile, screenX + TileSize, screenY);
            SpriteRenderer.BlitTile(buffer, _testTile, screenX, screenY + TileSize);
            SpriteRenderer.BlitTile(buffer, _testTile, screenX + TileSize, screenY + TileSize);
        }
    }

    private static void RenderPlaceholder(PixelBuffer buffer, int screenX, int screenY)
    {
        // Render Link as a bright white/green character outline so it's visible
        for (int py = 0; py < SpriteSize; py++)
        {
            for (int px = 0; px < SpriteSize; px++)
            {
                bool border = px == 0 || px == SpriteSize - 1 || py == 0 || py == SpriteSize - 1;
                if (border)
                    buffer.SetPixel(screenX + px, screenY + py, 0xFF, 0xFF, 0xFF, 0xFF);
                else
                    buffer.SetPixel(screenX + px, screenY + py, 0x24, 0xC8, 0x24, 0xFF);
            }
        }
    }

    /// <summary>
    /// Internal sprite frame definition: 4 tile IDs forming a 2x2 sprite + flip flag.
    /// </summary>
    private readonly record struct SpriteFrame(int TL, int TR, int BL, int BR, bool FlipH);
}
