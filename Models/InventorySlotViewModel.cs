using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ValheimCharacterApp.Models;

public sealed partial class InventorySlotViewModel : ObservableObject
{
    public int SlotIndex { get; set; }
    public int GridX { get; set; }
    public int GridY { get; set; }
    public bool IsHotbar => GridY == 0;
    public string HotbarLabel => IsHotbar ? $"{GridX + 1}" : string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasItem))]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    [NotifyPropertyChangedFor(nameof(Stack))]
    [NotifyPropertyChangedFor(nameof(ShowStack))]
    [NotifyPropertyChangedFor(nameof(IsEquipped))]
    [NotifyPropertyChangedFor(nameof(Quality))]
    [NotifyPropertyChangedFor(nameof(QualityStars))]
    [NotifyPropertyChangedFor(nameof(HasDurability))]
    [NotifyPropertyChangedFor(nameof(DurabilityPercent))]
    [NotifyPropertyChangedFor(nameof(DurabilityColor))]
    [NotifyPropertyChangedFor(nameof(IconRune))]
    [NotifyPropertyChangedFor(nameof(SlotBorderBrush))]
    private InventoryItem? _item;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SlotBorderBrush))]
    [NotifyPropertyChangedFor(nameof(SlotBorderThickness))]
    [NotifyPropertyChangedFor(nameof(SlotBackground))]
    private bool _isSelected;

    public string SlotBorderBrush => IsSelected ? "#E5A93C" : (HasItem ? "#2E3B4E" : "#1A222F");
    public double SlotBorderThickness => IsSelected ? 2 : 1;
    public string SlotBackground => IsSelected ? "#1E2A3C" : "#161F2C";

    public bool HasItem => Item != null;

    public string DisplayName => Item?.DisplayName ?? string.Empty;
    public int Stack => Item?.Stack ?? 0;
    public bool ShowStack => Stack > 1;

    public bool IsEquipped => Item?.IsEquipped ?? false;
    public int Quality => Item?.Quality ?? 1;
    public string QualityStars => Quality > 1 ? new string('★', Math.Min(Quality, 5)) : string.Empty;

    public bool HasDurability => Item != null && Item.Durability > 0;
    public int DurabilityPercent => Item?.DurabilityPercent ?? 100;

    public string DurabilityColor => DurabilityPercent switch
    {
        > 50 => "#4ade80",
        > 20 => "#facc15",
        _ => "#ef4444"
    };

    public string IconRune => Item switch
    {
        null => string.Empty,
        _ when Item.IsEquipped => "⚔️",
        _ when Item.Category == "Weapon" => "⚔️",
        _ when Item.Category == "Armor" => "🛡️",
        _ when Item.Category == "Tool" => "⛏️",
        _ when Item.Category == "Consumable" => "🍖",
        _ when Item.Category == "Utility" => "💍",
        _ when Item.Category == "Trophy" => "💀",
        _ when Item.Category == "Material" => "📦",
        _ => "ᛟ"
    };
}
