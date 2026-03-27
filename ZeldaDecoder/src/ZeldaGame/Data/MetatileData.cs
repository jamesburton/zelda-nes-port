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
    /// Returns collision type for overworld square indices based on NES Zelda tile content.
    /// Fill squares (uniform ground tiles) are walkable; textured terrain is solid.
    /// Squares 0-55 are valid overworld squares; 56+ are padding (walkable fallback).
    /// </summary>
    public static CollisionType GetDefaultCollision(int metatileId)
    {
        return metatileId switch
        {
            // Ground fill squares (uniform fill tiles)
            0 or 1 or 2 or 3 or 13 or 14 => CollisionType.Walkable,

            // Walkable terrain (grass, thin trees, ground edges, paths)
            // Squares 4-9 are ground/grass/tree variants used in walkable areas
            4 or 5 or 6 or 7 or 8 or 9 => CollisionType.Walkable,

            // Ladder/dock
            10 or 11 => CollisionType.Ladder,

            // Transition edges (walkable)
            12 or 15 => CollisionType.Walkable,

            // Stairs / cave entrance squares
            38 or 39 or 40 or 41 or 42 or 43 => CollisionType.Stairs,

            // Solid obstacles: rock walls, mountains, dense forest, water
            // Squares 16-17 (text/special), 18-37 (terrain features), 44+ (structures)
            // These form the borders and barriers of each screen
            _ => metatileId >= 56 ? CollisionType.Walkable : CollisionType.Solid,
        };
    }
}
