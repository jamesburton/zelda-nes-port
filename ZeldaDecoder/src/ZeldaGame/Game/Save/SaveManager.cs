using System.Text.Json;
using ZeldaGame.Game.Items;

namespace ZeldaGame.Game.Save;

/// <summary>
/// Manages save/load/delete operations for 3 save slots.
/// Uses injectable storage delegates for testability (not direct JsInterop in tests).
/// </summary>
public sealed class SaveManager
{
    private readonly Func<int, string?> _loadFn;
    private readonly Action<int, string> _saveFn;
    private readonly Action<int> _deleteFn;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = null, // PascalCase
        WriteIndented = false
    };

    /// <summary>Singleton instance (set via CreateWithJsInterop or test constructor).</summary>
    public static SaveManager? Instance { get; set; }

    /// <summary>
    /// Creates a SaveManager with injectable storage delegates (for testing).
    /// </summary>
    public SaveManager(Func<int, string?> loadFn, Action<int, string> saveFn, Action<int> deleteFn)
    {
        _loadFn = loadFn;
        _saveFn = saveFn;
        _deleteFn = deleteFn;
    }

    /// <summary>
    /// Loads a save slot. Returns null if slot is empty or data is invalid.
    /// </summary>
    public SaveData? LoadSlot(int slot)
    {
        var json = _loadFn(slot);
        if (string.IsNullOrEmpty(json))
            return null;

        try
        {
            return JsonSerializer.Deserialize<SaveData>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Saves data to a slot.
    /// </summary>
    public void SaveSlot(int slot, SaveData data)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions);
        _saveFn(slot, json);
    }

    /// <summary>
    /// Deletes a save slot.
    /// </summary>
    public void DeleteSlot(int slot)
    {
        _deleteFn(slot);
    }

    /// <summary>
    /// Returns all 3 save slots (null for empty slots).
    /// </summary>
    public SaveData?[] GetAllSlots()
    {
        return new[]
        {
            LoadSlot(1),
            LoadSlot(2),
            LoadSlot(3)
        };
    }

    /// <summary>
    /// Copies persistent fields from a live Inventory to a SaveData for saving.
    /// </summary>
    public static void PopulateFromInventory(SaveData data, Inventory inventory)
    {
        data.SwordLevel = inventory.SwordLevel;
        data.HasBoomerang = inventory.HasBoomerang;
        data.HasMagicalBoomerang = inventory.HasMagicalBoomerang;
        data.HasBow = inventory.HasBow;
        data.HasSilverArrow = inventory.HasSilverArrow;
        data.MaxBombs = inventory.MaxBombs;
        data.HasBlueCandle = inventory.HasBlueCandle;
        data.HasRedCandle = inventory.HasRedCandle;
        data.HasWand = inventory.HasWand;
        data.HasBook = inventory.HasBook;
        data.HasRaft = inventory.HasRaft;
        data.HasLadder = inventory.HasLadder;
        data.HasStepladder = inventory.HasStepladder;
        data.HasRecorder = inventory.HasRecorder;
        data.HasPowerBracelet = inventory.HasPowerBracelet;
        data.HasBlueRing = inventory.HasBlueRing;
        data.HasRedRing = inventory.HasRedRing;
        data.HasMagicShield = inventory.HasMagicShield;
        data.HasMagicKey = inventory.HasMagicKey;
        data.HasLetter = inventory.HasLetter;
        data.HasFood = inventory.HasFood;

        // Copy triforce pieces
        data.TriforcePieces = new HashSet<int>();
        for (int i = 1; i <= 8; i++)
        {
            if (inventory.HasTriforcePiece(i))
                data.TriforcePieces.Add(i);
        }
    }

    /// <summary>
    /// Restores inventory from a SaveData on continue/load.
    /// </summary>
    public static void ApplyToInventory(SaveData data, Inventory inventory)
    {
        inventory.SwordLevel = data.SwordLevel;
        inventory.HasBoomerang = data.HasBoomerang;
        inventory.HasMagicalBoomerang = data.HasMagicalBoomerang;
        inventory.HasBow = data.HasBow;
        inventory.HasSilverArrow = data.HasSilverArrow;
        inventory.MaxBombs = data.MaxBombs;
        inventory.HasBlueCandle = data.HasBlueCandle;
        inventory.HasRedCandle = data.HasRedCandle;
        inventory.HasWand = data.HasWand;
        inventory.HasBook = data.HasBook;
        inventory.HasRaft = data.HasRaft;
        inventory.HasLadder = data.HasLadder;
        inventory.HasStepladder = data.HasStepladder;
        inventory.HasRecorder = data.HasRecorder;
        inventory.HasPowerBracelet = data.HasPowerBracelet;
        inventory.HasBlueRing = data.HasBlueRing;
        inventory.HasRedRing = data.HasRedRing;
        inventory.HasMagicShield = data.HasMagicShield;
        inventory.HasMagicKey = data.HasMagicKey;
        inventory.HasLetter = data.HasLetter;
        inventory.HasFood = data.HasFood;

        // Restore triforce pieces
        foreach (var piece in data.TriforcePieces)
        {
            inventory.AddTriforcePiece(piece);
        }
    }
}
