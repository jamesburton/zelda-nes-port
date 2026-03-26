using ZeldaGame.Audio;
using ZeldaGame.Game.Player;

namespace ZeldaGame.Game.Items;

/// <summary>
/// Represents a dropped or placed item in the world that can be picked up.
/// </summary>
public sealed class DroppedItem
{
    public int X { get; set; }
    public int Y { get; set; }
    public ItemId ItemId { get; set; }
    public bool IsCollected { get; set; }

    /// <summary>Optional parameter (e.g., dungeon number for keys/maps).</summary>
    public int Parameter { get; set; }

    /// <summary>Frames remaining for despawn timer. 0 = no timer (room items).</summary>
    public int DespawnTimer { get; set; }
}

/// <summary>
/// Manages item pickup detection and inventory integration.
/// When player overlaps a dropped item, it is collected with a brief pickup animation.
/// </summary>
public sealed class ItemPickup
{
    /// <summary>Active dropped items on the current screen.</summary>
    public List<DroppedItem> Items { get; } = new();

    /// <summary>True when the player is in the pickup animation (item raised above head).</summary>
    public bool IsPickingUp { get; private set; }

    /// <summary>Remaining frames of pickup animation freeze (30 frames).</summary>
    public int PickupAnimationTimer { get; private set; }

    /// <summary>The item being displayed in the pickup animation.</summary>
    public ItemId PickupDisplayItem { get; private set; }

    private const int PickupAnimationDuration = 30;
    private const int PickupRadius = 12; // pixel overlap threshold

    /// <summary>
    /// Adds a dropped item to the current screen.
    /// </summary>
    public void AddItem(int x, int y, ItemId itemId, int parameter = 0, int despawnFrames = 0)
    {
        Items.Add(new DroppedItem
        {
            X = x,
            Y = y,
            ItemId = itemId,
            Parameter = parameter,
            DespawnTimer = despawnFrames
        });
    }

    /// <summary>
    /// Clears all items (screen change).
    /// </summary>
    public void Clear()
    {
        Items.Clear();
        IsPickingUp = false;
        PickupAnimationTimer = 0;
    }

    /// <summary>
    /// Updates pickup detection and animation. Returns true if player is frozen for animation.
    /// </summary>
    public bool Update(PlayerState player)
    {
        // Handle ongoing pickup animation
        if (IsPickingUp)
        {
            PickupAnimationTimer--;
            if (PickupAnimationTimer <= 0)
            {
                IsPickingUp = false;
                PickupDisplayItem = ItemId.None;
            }
            return IsPickingUp; // true = still frozen
        }

        // Update despawn timers
        for (int i = Items.Count - 1; i >= 0; i--)
        {
            if (Items[i].DespawnTimer > 0)
            {
                Items[i].DespawnTimer--;
                if (Items[i].DespawnTimer <= 0)
                {
                    Items.RemoveAt(i);
                    continue;
                }
            }
        }

        // Check for pickup overlap
        for (int i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            if (item.IsCollected) continue;

            int dx = Math.Abs((player.X + 8) - (item.X + 8));
            int dy = Math.Abs((player.Y + 8) - (item.Y + 8));

            if (dx < PickupRadius && dy < PickupRadius)
            {
                CollectItem(item, player);
                item.IsCollected = true;
                Items.RemoveAt(i);
                return IsPickingUp;
            }
        }

        return false;
    }

    /// <summary>
    /// Applies the item to player inventory and triggers pickup animation for major items.
    /// </summary>
    private void CollectItem(DroppedItem item, PlayerState player)
    {
        var inv = player.Inventory;

        switch (item.ItemId)
        {
            // --- Instant pickups (no animation freeze) ---
            case ItemId.Heart:
                player.HP = Math.Min(player.MaxHP, player.HP + 2);
                AudioManager.Instance?.PlaySfx(SfxId.HeartPickup);
                return; // No animation
            case ItemId.Fairy:
                player.HP = Math.Min(player.MaxHP, player.HP + 6);
                AudioManager.Instance?.PlaySfx(SfxId.Fairy);
                return;
            case ItemId.Rupee:
                inv.RupeeCount++;
                AudioManager.Instance?.PlaySfx(SfxId.RupeeClink);
                return;
            case ItemId.FiveRupees:
                inv.RupeeCount += 5;
                AudioManager.Instance?.PlaySfx(SfxId.RupeeClink);
                return;
            case ItemId.Clock:
                // Freezes all enemies (handled externally)
                AudioManager.Instance?.PlaySfx(SfxId.ItemPickupSmall);
                return;

            // --- Dungeon-scoped items ---
            case ItemId.Key:
                inv.AddKey(item.Parameter);
                AudioManager.Instance?.PlaySfx(SfxId.ItemPickupSmall);
                return;
            case ItemId.Map:
                inv.AddMap(item.Parameter);
                AudioManager.Instance?.PlaySfx(SfxId.ItemPickupSmall);
                break;
            case ItemId.Compass:
                inv.AddCompass(item.Parameter);
                AudioManager.Instance?.PlaySfx(SfxId.ItemPickupSmall);
                break;
            case ItemId.TriforcePiece:
                inv.AddTriforcePiece(item.Parameter);
                AudioManager.Instance?.PlaySfx(SfxId.TriforceGet);
                AudioManager.Instance?.PlayTrack(MusicTrackId.Triforce);
                break;

            // --- Major items (trigger animation) ---
            case ItemId.HeartContainer:
                player.MaxHP += 2;
                player.HP = player.MaxHP;
                break;
            case ItemId.Boomerang:
                inv.HasBoomerang = true;
                break;
            case ItemId.MagicalBoomerang:
                inv.HasMagicalBoomerang = true;
                break;
            case ItemId.Bomb:
                inv.BombCount = Math.Min(inv.MaxBombs, inv.BombCount + 4);
                AudioManager.Instance?.PlaySfx(SfxId.ItemPickupSmall);
                return;
            case ItemId.Bow:
                inv.HasBow = true;
                break;
            case ItemId.Arrow:
            case ItemId.SilverArrow:
                inv.HasSilverArrow = item.ItemId == ItemId.SilverArrow;
                break;
            case ItemId.BlueCandle:
                inv.HasBlueCandle = true;
                break;
            case ItemId.RedCandle:
                inv.HasRedCandle = true;
                break;
            case ItemId.Wand:
                inv.HasWand = true;
                break;
            case ItemId.Book:
                inv.HasBook = true;
                break;
            case ItemId.Raft:
                inv.HasRaft = true;
                break;
            case ItemId.Ladder:
                inv.HasLadder = true;
                break;
            case ItemId.Recorder:
                inv.HasRecorder = true;
                break;
            case ItemId.PowerBracelet:
                inv.HasPowerBracelet = true;
                break;
            case ItemId.BlueRing:
                inv.HasBlueRing = true;
                break;
            case ItemId.RedRing:
                inv.HasRedRing = true;
                break;
            case ItemId.MagicShield:
                inv.HasMagicShield = true;
                break;
            case ItemId.MagicKey:
                inv.HasMagicKey = true;
                break;
            case ItemId.Letter:
                inv.HasLetter = true;
                break;
            case ItemId.Food:
                inv.HasFood = true;
                break;
            case ItemId.WoodenSword:
                inv.SwordLevel = Math.Max(inv.SwordLevel, 1);
                break;
            case ItemId.WhiteSword:
                inv.SwordLevel = Math.Max(inv.SwordLevel, 2);
                break;
            case ItemId.MagicalSword:
                inv.SwordLevel = 3;
                break;
            default:
                return; // Unknown item, no animation
        }

        // SFX for major items (unless TriforceGet already played above)
        if (item.ItemId != ItemId.TriforcePiece)
        {
            AudioManager.Instance?.PlaySfx(SfxId.ItemPickupBig);
        }

        // Trigger pickup animation for major items
        IsPickingUp = true;
        PickupAnimationTimer = PickupAnimationDuration;
        PickupDisplayItem = item.ItemId;
    }
}
