using ZeldaGame.Game.Items;

namespace ZeldaGame.Game.Caves;

/// <summary>
/// Represents a single item for sale in a shop.
/// </summary>
public sealed class ShopItem
{
    public ItemId ItemId { get; set; }
    public int Price { get; set; }
    public bool IsSold { get; set; }
    public int Parameter { get; set; }
}

/// <summary>
/// Manages shop interaction state: items for sale, cursor selection, and purchase logic.
/// Shops display 1-3 items with prices. Player walks to item and presses A to buy.
/// </summary>
public sealed class ShopInteraction
{
    private ShopItem[] _items = Array.Empty<ShopItem>();

    /// <summary>Currently selected item slot (0-2).</summary>
    public int CursorPosition { get; set; }

    /// <summary>Items currently for sale.</summary>
    public ShopItem[] Items => _items;

    /// <summary>
    /// Sets the items available in this shop.
    /// </summary>
    public void SetItems(ShopItem[] items)
    {
        _items = items;
        CursorPosition = 0;
    }

    /// <summary>
    /// Moves cursor left.
    /// </summary>
    public void MoveCursorLeft()
    {
        if (CursorPosition > 0)
            CursorPosition--;
    }

    /// <summary>
    /// Moves cursor right.
    /// </summary>
    public void MoveCursorRight()
    {
        if (CursorPosition < _items.Length - 1)
            CursorPosition++;
    }

    /// <summary>
    /// Attempts to purchase the item at the given slot index.
    /// Returns true if purchase succeeded (sufficient rupees, item not already sold).
    /// Deducts rupees and adds item to inventory on success.
    /// </summary>
    public bool TryPurchase(int slotIndex, Inventory inventory)
    {
        if (slotIndex < 0 || slotIndex >= _items.Length)
            return false;

        var item = _items[slotIndex];
        if (item.IsSold)
            return false;

        if (inventory.RupeeCount < item.Price)
            return false;

        // Deduct rupees
        inventory.RupeeCount -= item.Price;

        // Add item to inventory
        ApplyItemToInventory(item, inventory);

        // Mark as sold
        item.IsSold = true;
        return true;
    }

    /// <summary>
    /// Attempts to purchase the item at the current cursor position.
    /// </summary>
    public bool TryPurchaseAtCursor(Inventory inventory)
    {
        return TryPurchase(CursorPosition, inventory);
    }

    /// <summary>
    /// Applies a purchased item to the player's inventory.
    /// </summary>
    private static void ApplyItemToInventory(ShopItem shopItem, Inventory inventory)
    {
        switch (shopItem.ItemId)
        {
            case ItemId.BlueCandle:
                inventory.HasBlueCandle = true;
                break;
            case ItemId.Key:
                inventory.AddKey(shopItem.Parameter);
                break;
            case ItemId.Bomb:
                inventory.BombCount = Math.Min(inventory.MaxBombs, inventory.BombCount + 4);
                break;
            case ItemId.BlueRing:
                inventory.HasBlueRing = true;
                break;
            case ItemId.MagicShield:
                inventory.HasMagicShield = true;
                break;
            case ItemId.Food:
                inventory.HasFood = true;
                break;
            case ItemId.Arrow:
                // Arrow for bow
                break;
            case ItemId.Potion:
                inventory.PotionCount = Math.Max(inventory.PotionCount, 1);
                break;
            case ItemId.HeartContainer:
                // Handled elsewhere (not typically in shops)
                break;
            default:
                // Generic item add -- extend as needed
                break;
        }
    }

    /// <summary>
    /// Checks if all items in the shop have been sold.
    /// </summary>
    public bool AllSold => Array.TrueForAll(_items, i => i.IsSold);
}
