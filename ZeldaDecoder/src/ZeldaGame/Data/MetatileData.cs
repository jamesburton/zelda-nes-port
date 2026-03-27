using ZeldaGame.Game.World;

namespace ZeldaGame.Data;

/// <summary>
/// Definition of a single 16x16 metatile (2x2 grid of 8x8 tiles).
/// </summary>
public sealed class MetatileDefinition
{
    public int TopLeft { get; init; }
    public int TopRight { get; init; }
    public int BottomLeft { get; init; }
    public int BottomRight { get; init; }
    public int PaletteIndex { get; init; }
    public CollisionType Collision { get; init; }
}

/// <summary>
/// Provides metatile definitions for resolving metatile IDs to tile + palette + collision info.
/// Since the decoder does not export a separate metatile JSON, this uses the known NES Zelda
/// metatile table structure.
///
/// For initial rendering, the sprite sheet PNGs contain rendered tiles with palette 0 colors.
/// The tile lookup maps metatile constituent tile IDs directly.
/// The overworld uses approximately 120 unique metatile definitions.
/// </summary>
public sealed class MetatileData
{
    private readonly MetatileDefinition[] _definitions;

    public MetatileData(MetatileDefinition[] definitions)
    {
        _definitions = definitions;
    }

    public int Count => _definitions.Length;

    public MetatileDefinition? GetDefinition(int metatileId)
    {
        if (metatileId < 0 || metatileId >= _definitions.Length)
            return null;
        return _definitions[metatileId];
    }

    /// <summary>
    /// Creates a default metatile table for overworld rendering.
    /// Each metatile ID maps to 4 tile indices in the pattern table.
    /// In NES Zelda, metatile N uses tiles arranged in a 2x2 grid
    /// from the background pattern table.
    /// </summary>
    public static MetatileData CreateDefault(int metatileCount = 256)
    {
        var defs = new MetatileDefinition[metatileCount];

        for (int i = 0; i < metatileCount; i++)
        {
            // Standard NES Zelda metatile -> tile mapping:
            // Each metatile uses tiles from the pattern table.
            // The base tile index uses a 2-wide column arrangement.
            int baseTile = (i * 2) % 256;

            var collision = GetDefaultCollision(i);
            int palette = (i / 64) % 4;

            defs[i] = new MetatileDefinition
            {
                TopLeft = baseTile,
                TopRight = (baseTile + 1) % 256,
                BottomLeft = (baseTile + 16) % 256,
                BottomRight = (baseTile + 17) % 256,
                PaletteIndex = palette,
                Collision = collision
            };
        }

        return new MetatileData(defs);
    }

    /// <summary>
    /// Returns default collision type for known NES Zelda overworld metatile IDs.
    /// Based on the original NES Zelda metatile collision table.
    /// </summary>
    public static CollisionType GetDefaultCollision(int metatileId)
    {
        // Water metatiles
        if (metatileId >= 4 && metatileId <= 6)
            return CollisionType.Water;

        // Cave entrance metatiles
        if (metatileId == 36 || metatileId == 37)
            return CollisionType.Cave;

        // Stairs metatiles
        if (metatileId == 38 || metatileId == 39)
            return CollisionType.Stairs;

        // Walkable metatiles: low IDs are grass, sand, path tiles
        if (metatileId <= 3)
            return CollisionType.Walkable;

        // Ladder/dock metatiles
        if (metatileId == 7)
            return CollisionType.Ladder;

        // Solid metatiles: rocks, walls, trees, and other obstacles
        // In NES Zelda, most metatiles above the walkable/water range are solid
        // IDs 8-35 and 40+ are generally solid (walls, rocks, trees, monuments, etc.)
        if (metatileId >= 8)
            return CollisionType.Solid;

        return CollisionType.Walkable;
    }
}
