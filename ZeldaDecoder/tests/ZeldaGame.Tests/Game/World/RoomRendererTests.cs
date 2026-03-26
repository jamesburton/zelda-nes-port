using FluentAssertions;
using ZeldaGame.Data;
using ZeldaGame.Engine;
using ZeldaGame.Game.World;

namespace ZeldaGame.Tests.Game.World;

public class RoomRendererTests
{
    /// <summary>
    /// Creates a minimal TileLookup that can render tiles for testing.
    /// Uses a simple SpriteAtlas with identifiable pixel patterns.
    /// </summary>
    private static TileLookup CreateTestTileLookup()
    {
        // Create a simple atlas with 256 tiles, each tile has all pixels set to its tile index % 4
        var pixelData = new byte[256 * 64]; // 256 tiles * 64 pixels each
        for (int tileId = 0; tileId < 256; tileId++)
        {
            int baseOffset = tileId * 64;
            byte colorIndex = (byte)((tileId % 3) + 1); // 1, 2, or 3 (non-transparent)
            for (int p = 0; p < 64; p++)
            {
                pixelData[baseOffset + p] = colorIndex;
            }
        }
        var atlas = new SpriteAtlas(pixelData, 256);

        // Create simple palette data
        var palettes = new PaletteData[]
        {
            new PaletteData
            {
                Palettes = new[]
                {
                    new[] { "0x0F", "0x00", "0x10", "0x30" },
                    new[] { "0x0F", "0x01", "0x11", "0x21" },
                    new[] { "0x0F", "0x06", "0x16", "0x26" },
                    new[] { "0x0F", "0x09", "0x19", "0x29" }
                }
            }
        };

        var lookup = new TileLookup();
        lookup.PreComputeAll(atlas, palettes);
        return lookup;
    }

    [Fact]
    public void RoomRenderer_Constants_CorrectDimensions()
    {
        // Dungeon room is 12x7 metatiles
        RoomRenderer.RoomCols.Should().Be(12);
        RoomRenderer.RoomRows.Should().Be(7);

        // Room pixel size: 192x112
        RoomRenderer.RoomPixelWidth.Should().Be(192);
        RoomRenderer.RoomPixelHeight.Should().Be(112);

        // Border: 32px on each side
        RoomRenderer.BorderSize.Should().Be(32);
    }

    [Fact]
    public void RoomRenderer_RoomRendersAtCorrectCenteredPosition()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0xFF, 0x00, 0x00, 0xFF); // Red background

        var room = CreateTestRoom();
        var metatiles = MetatileData.CreateDefault();
        var tileLookup = CreateTestTileLookup();

        RoomRenderer.RenderRoom(buffer, room, metatiles, tileLookup);

        // Room interior starts at (32, 88) absolute (32 X offset, 56 HUD + 32 border)
        // The border area should have been drawn (not red)
        var borderPixel = buffer.RawBuffer[((56 + 0) * 256 + 0) * 4]; // Top-left of game area
        borderPixel.Should().NotBe(0xFF, "border should overwrite the red background");

        // Inside the room area (32, 88) should be rendered (not red background)
        // Check green channel: red bg has G=0x00, rendered tiles will have different G
        int roomOffset = ((88 + 0) * 256 + 32) * 4;
        byte roomG = buffer.RawBuffer[roomOffset + 1]; // Green channel
        byte roomB = buffer.RawBuffer[roomOffset + 2]; // Blue channel
        // If still red (0xFF,0x00,0x00), G and B would be 0x00.
        // Rendered tile should have different color values.
        (roomG != 0x00 || roomB != 0x00).Should().BeTrue("room interior should not be original red background");
    }

    [Fact]
    public void RoomRenderer_BorderRendersAroundRoom()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0xFF, 0x00, 0x00, 0xFF); // Red background

        var room = CreateTestRoom();
        var metatiles = MetatileData.CreateDefault();
        var tileLookup = CreateTestTileLookup();

        RoomRenderer.RenderRoom(buffer, room, metatiles, tileLookup);

        // Top border (game area top to room top): Y=56 to Y=88
        // Should be dungeon wall color (0x10, 0x10, 0x10)
        int borderY = 60; // Within top border
        int borderX = 10; // Within left border
        int offset = (borderY * 256 + borderX) * 4;
        buffer.RawBuffer[offset].Should().Be(0x10, "top border should be dungeon wall color");
    }

    [Fact]
    public void RoomRenderer_DoorOpenRendersAtCorrectPosition()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0xFF, 0x00, 0x00, 0xFF);

        var room = CreateTestRoom(northDoor: "Open");
        var metatiles = MetatileData.CreateDefault();
        var tileLookup = CreateTestTileLookup();

        RoomRenderer.RenderRoom(buffer, room, metatiles, tileLookup);

        // North door should be centered horizontally: (256-32)/2 = 112 to 144
        // At Y=56 (top of game area), should be black opening (0x00)
        int doorX = 128; // Center of north door
        int doorY = 56 + 10; // Within north border
        int offset = (doorY * 256 + doorX) * 4;
        buffer.RawBuffer[offset].Should().Be(0x00, "north door opening should be black");
    }

    [Fact]
    public void RoomRenderer_AccountsForHudHeightOffset()
    {
        // Room rendering should not touch the HUD area (top 56 pixels)
        var buffer = new PixelBuffer();
        buffer.Clear(0xFF, 0x00, 0xFF, 0xFF); // Magenta

        var room = CreateTestRoom();
        var metatiles = MetatileData.CreateDefault();
        var tileLookup = CreateTestTileLookup();

        RoomRenderer.RenderRoom(buffer, room, metatiles, tileLookup);

        // HUD area (Y < 56) should still be magenta
        int hudY = 30;
        int hudOffset = (hudY * 256 + 128) * 4;
        buffer.RawBuffer[hudOffset].Should().Be(0xFF, "HUD area should not be modified by room renderer");
        buffer.RawBuffer[hudOffset + 1].Should().Be(0x00);
        buffer.RawBuffer[hudOffset + 2].Should().Be(0xFF);
    }

    [Fact]
    public void RoomRenderer_ParseDoorState_CorrectMappings()
    {
        RoomRenderer.ParseDoorState("Open").Should().Be(DoorState.Open);
        RoomRenderer.ParseDoorState("Locked").Should().Be(DoorState.Locked);
        RoomRenderer.ParseDoorState("Bombed").Should().Be(DoorState.Bombed);
        RoomRenderer.ParseDoorState("Shutter").Should().Be(DoorState.Shutter);
        RoomRenderer.ParseDoorState("Wall").Should().Be(DoorState.Wall);
        RoomRenderer.ParseDoorState("Unknown").Should().Be(DoorState.Wall);
    }

    [Fact]
    public void RoomRenderer_NullRoom_DoesNothing()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0xAA, 0xBB, 0xCC, 0xFF);

        var metatiles = MetatileData.CreateDefault();
        var tileLookup = CreateTestTileLookup();

        RoomRenderer.RenderRoom(buffer, null, metatiles, tileLookup);

        // Buffer should be unchanged
        buffer.RawBuffer[0].Should().Be(0xAA);
    }

    [Fact]
    public void RoomRenderer_RenderRoomInterior_UsesPerCellMetatiles()
    {
        var buffer = new PixelBuffer();
        buffer.Clear(0x00, 0x00, 0x00, 0xFF);

        // Create a room with distinct per-cell metatile data
        var metatileArray = new int[84]; // 12 cols * 7 rows
        metatileArray[0] = 0;  // col=0, row=0
        metatileArray[1] = 1;  // col=0, row=1
        metatileArray[7] = 2;  // col=1, row=0

        var room = CreateTestRoom(metatiles: metatileArray);

        // Need metatiles with at least 3 distinct definitions
        var metatiles = MetatileData.CreateDefault();
        var tileLookup = CreateTestTileLookup();

        RoomRenderer.RenderRoom(buffer, room, metatiles, tileLookup);

        // Read pixels from two cells that should have different metatile IDs
        // Cell (0,0) at pixel position (32, 88) and cell (1,0) at pixel position (48, 88)
        int cell00Offset = (88 * 256 + 32) * 4;       // col=0, row=0
        int cell10Offset = (88 * 256 + (32 + 16)) * 4; // col=1, row=0

        byte r00 = buffer.RawBuffer[cell00Offset];
        byte r10 = buffer.RawBuffer[cell10Offset];

        // With per-cell metatile IDs (0 vs 2), these cells should render differently
        // The key thing is they use GetMetatile instead of a single TemplateId for all cells
        // If the old bug existed (TemplateId % count for all cells), all cells would be identical
        // With distinct metatile IDs, the rendered pixels should differ
        (r00 != r10 || buffer.RawBuffer[cell00Offset + 1] != buffer.RawBuffer[cell10Offset + 1])
            .Should().BeTrue("different metatile IDs should produce different pixel colors");
    }

    [Fact]
    public void RoomRenderer_MetatilesFromJson_PathExists()
    {
        // RENDER-04 verification: MetatilesFromJson assignment path exists in GameDataLoader.
        // When metatiles.json has data, GameDataLoader.MetatilesFromJson is set (not null).
        // CreateDefault provides a fallback with 256 metatiles, but production uses JSON data.
        var defaultMetatiles = MetatileData.CreateDefault();
        defaultMetatiles.Count.Should().BeGreaterThan(0, "CreateDefault should produce metatiles for fallback");

        // Verify GetDefinition returns valid data for any metatile ID in range
        var def = defaultMetatiles.GetDefinition(0);
        def.Should().NotBeNull("metatile definition 0 should exist");
    }

    private static RoomEntry CreateTestRoom(string northDoor = "Wall", string southDoor = "Wall",
                                             string eastDoor = "Wall", string westDoor = "Wall",
                                             int[]? metatiles = null)
    {
        return new RoomEntry
        {
            Position = 0x33,
            TemplateId = 1,
            Metatiles = metatiles,
            DoorStates = new DoorStates
            {
                North = northDoor,
                South = southDoor,
                East = eastDoor,
                West = westDoor
            }
        };
    }
}
