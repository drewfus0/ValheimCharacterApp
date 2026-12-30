using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ValheimCharacterApp.Models;

public sealed partial class InventorySlotViewModel : ObservableObject
{
    private static readonly IBrush SelectedBorderBrush = Brush.Parse("#E5A93C");
    private static readonly IBrush ForgeSafeBorderBrush = Brush.Parse("#228B56");
    private static readonly IBrush ForgeZeroBorderBrush = Brush.Parse("#7F2B33");
    private static readonly IBrush ItemBorderBrush = Brush.Parse("#2E3B4E");
    private static readonly IBrush EmptyBorderBrush = Brush.Parse("#1A222F");

    private static readonly IBrush SelectedBackground = Brush.Parse("#1E2A3C");
    private static readonly IBrush NormalBackground = Brush.Parse("#161F2C");

    private static readonly Thickness SelectedThickness = new(2);
    private static readonly Thickness NormalThickness = new(1);

    private static readonly IBrush DurabilityGreen = Brush.Parse("#4ade80");
    private static readonly IBrush DurabilityYellow = Brush.Parse("#facc15");
    private static readonly IBrush DurabilityRed = Brush.Parse("#ef4444");

    public int SlotIndex { get; set; }
    public int GridX { get; set; }
    public int GridY { get; set; }
    public bool IsHotbar => GridY == 0;
    public string HotbarLabel => IsHotbar ? $"{GridX + 1}" : string.Empty;

    public Action<InventorySlotViewModel>? OnSelected { get; set; }

    [RelayCommand]
    private void Select()
    {
        OnSelected?.Invoke(this);
    }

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
    [NotifyPropertyChangedFor(nameof(IconBitmap))]
    [NotifyPropertyChangedFor(nameof(HasIcon))]
    [NotifyPropertyChangedFor(nameof(ShowFallbackRune))]
    [NotifyPropertyChangedFor(nameof(SlotBorderBrush))]
    [NotifyPropertyChangedFor(nameof(IsForgeUpgradable))]
    [NotifyPropertyChangedFor(nameof(HasSafeForgeUpgrades))]
    [NotifyPropertyChangedFor(nameof(ForgeBadgeText))]
    [NotifyPropertyChangedFor(nameof(ForgeBadgeBackground))]
    [NotifyPropertyChangedFor(nameof(ForgeBadgeBorder))]
    [NotifyPropertyChangedFor(nameof(ForgeBadgeForeground))]
    [NotifyPropertyChangedFor(nameof(SlotTooltip))]
    private InventoryItem? _item;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SlotBorderBrush))]
    [NotifyPropertyChangedFor(nameof(SlotBorderThickness))]
    [NotifyPropertyChangedFor(nameof(SlotBackground))]
    private bool _isSelected;

    public IBrush SlotBorderBrush => IsSelected
        ? SelectedBorderBrush
        : HasSafeForgeUpgrades
            ? ForgeSafeBorderBrush
            : IsForgeUpgradable
                ? ForgeZeroBorderBrush
                : (HasItem ? ItemBorderBrush : EmptyBorderBrush);
    public Thickness SlotBorderThickness => IsSelected ? SelectedThickness : NormalThickness;
    public IBrush SlotBackground => IsSelected ? SelectedBackground : NormalBackground;

    public bool IsForgeUpgradable => Item?.IsForgeUpgradable ?? false;
    public bool HasSafeForgeUpgrades => Item?.HasSafeForgeUpgrades ?? false;
    public string ForgeBadgeText => Item?.ForgeBadgeText ?? string.Empty;
    public IBrush ForgeBadgeBackground => Item?.ForgeBadgeBackground ?? NormalBackground;
    public IBrush ForgeBadgeBorder => Item?.ForgeBadgeBorder ?? ItemBorderBrush;
    public IBrush ForgeBadgeForeground => Item?.ForgeBadgeForeground ?? DurabilityGreen;
    public string? SlotTooltip => Item?.ForgeTooltipSummary;

    public bool HasItem => Item != null;
    public Bitmap? IconBitmap => Item?.IconBitmap;
    public bool HasIcon => Item?.HasIcon ?? false;
    public bool ShowFallbackRune => HasItem && !HasIcon;

    public string DisplayName => Item?.DisplayName ?? string.Empty;
    public int Stack => Item?.Stack ?? 0;
    public bool ShowStack => Stack > 1;

    public bool IsEquipped => Item?.IsEquipped ?? false;
    public int Quality => Item?.Quality ?? 1;
    public string QualityStars => Quality > 1 ? new string('★', Math.Min(Quality, 5)) : string.Empty;

    public bool HasDurability => Item != null && Item.Durability > 0;
    public int DurabilityPercent => Item?.DurabilityPercent ?? 100;

    public IBrush DurabilityColor => DurabilityPercent switch
    {
        > 50 => DurabilityGreen,
        > 20 => DurabilityYellow,
        _ => DurabilityRed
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
