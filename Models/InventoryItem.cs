using System;
using System.Collections.Generic;
using Avalonia.Media.Imaging;

namespace ValheimCharacterApp.Models;

public sealed class InventoryItem
{
    public int PrefabHash { get; set; }
    public string PrefabName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "Misc";

    public int GridX { get; set; }
    public int GridY { get; set; }

    public int Stack { get; set; } = 1;
    public int Quality { get; set; } = 1;
    public int Variant { get; set; }
    public float Durability { get; set; }
    public float MaxDurability { get; set; } = 100f;
    public int DurabilityPercent => MaxDurability > 0 ? (int)Math.Clamp(Math.Round(Durability / MaxDurability * 100), 0, 100) : 100;

    public bool IsEquipped { get; set; }
    public bool IsPickedUp { get; set; }
    public bool IsCheated { get; set; }
    public byte WorldLevel { get; set; }

    public long CrafterId { get; set; }
    public string CrafterName { get; set; } = string.Empty;

    public Dictionary<string, string> CustomData { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public bool ShowStack => Stack > 1;
    public bool HasCustomData => CustomData.Count > 0;

    public bool IsHotbar => GridY == 0;
    public int HotbarSlot => GridY == 0 ? GridX + 1 : 0;

    public string SlotDisplay => IsHotbar ? $"Hotbar #{HotbarSlot}" : $"Bag ({GridX + 1}, {GridY + 1})";

    public Bitmap? IconBitmap => Services.GameIconService.GetItemIcon(PrefabName, DisplayName);
    public bool HasIcon => IconBitmap != null;
}
