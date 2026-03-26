namespace ZeldaGame.Game.Items;

/// <summary>
/// Item identifiers matching all collectible items in NES Zelda.
/// Used for inventory tracking and B-button weapon selection.
/// </summary>
public enum ItemId
{
    None = 0,

    // Swords (not B-equippable, auto-used with A-button)
    WoodenSword = 1,
    WhiteSword = 2,
    MagicalSword = 3,

    // B-button weapons
    Boomerang = 10,
    MagicalBoomerang = 11,
    Bomb = 12,
    Bow = 13,
    Arrow = 14,
    SilverArrow = 15,
    BlueCandle = 16,
    RedCandle = 17,
    Wand = 18,
    Book = 19,

    // Utility items
    Raft = 30,
    Ladder = 31,
    Stepladder = 32,
    Recorder = 33,
    PowerBracelet = 34,

    // Defensive items
    BlueRing = 40,
    RedRing = 41,
    MagicShield = 42,

    // Dungeon items
    Map = 50,
    Compass = 51,
    MagicKey = 52,
    Key = 53,
    TriforcePiece = 54,

    // Consumables / pickup
    HeartContainer = 60,
    Heart = 61,
    Fairy = 62,
    Rupee = 63,
    FiveRupees = 64,
    Clock = 65,

    // Other
    Letter = 70,
    Potion = 71,
    SecondPotion = 72,
    Food = 73,
}
