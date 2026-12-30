using System;
using System.Collections.Generic;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace ValheimCharacterApp.Models;

public sealed class InventoryItem
{
    private static readonly IBrush ForgeSafeBgBrush = Brush.Parse("#143825");
    private static readonly IBrush ForgeSafeBorderBrush = Brush.Parse("#22C55E");
    private static readonly IBrush ForgeSafeFgBrush = Brush.Parse("#4ADE80");

    private static readonly IBrush ForgeZeroBgBrush = Brush.Parse("#381717");
    private static readonly IBrush ForgeZeroBorderBrush = Brush.Parse("#EF4444");
    private static readonly IBrush ForgeZeroFgBrush = Brush.Parse("#F87171");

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

    public ForgeUpgradePrediction? ForgePrediction { get; set; }

    public bool IsForgeUpgradable => ForgePrediction is { IsSupportedSaveVersion: true };
    public int ForgeSafeUpgradesCount => ForgePrediction?.SafeUpgradesCount ?? 0;
    public bool HasSafeForgeUpgrades => IsForgeUpgradable && ForgeSafeUpgradesCount > 0;
    public string ForgeBadgeText => !IsForgeUpgradable ? string.Empty : (ForgeSafeUpgradesCount > 0 ? $"+{ForgeSafeUpgradesCount}" : "0");
    public string ForgeListBadgeText => !IsForgeUpgradable ? string.Empty : (ForgeSafeUpgradesCount > 0 ? $"✨ +{ForgeSafeUpgradesCount}" : "✨ 0 (breaks)");
    public IBrush ForgeBadgeBackground => HasSafeForgeUpgrades ? ForgeSafeBgBrush : ForgeZeroBgBrush;
    public IBrush ForgeBadgeBorder => HasSafeForgeUpgrades ? ForgeSafeBorderBrush : ForgeZeroBorderBrush;
    public IBrush ForgeBadgeForeground => HasSafeForgeUpgrades ? ForgeSafeFgBrush : ForgeZeroFgBrush;

    public string ForgeTooltipSummary
    {
        get
        {
            var title = $"{DisplayName} (★{Quality})";
            if (!IsForgeUpgradable || ForgePrediction == null)
                return title;
            var idolNote = ForgePrediction.HasRequiredIdol ? $"\nIdol: {ForgePrediction.RequiredIdolName} ({ForgePrediction.IdolBagSummary})" : string.Empty;
            return $"{title}\nForge of Potential: {ForgePrediction.Headline}{idolNote}";
        }
    }

    public bool ShowStack => Stack > 1;
    public bool HasCustomData => CustomData.Count > 0;

    public bool IsHotbar => GridY == 0;
    public int HotbarSlot => GridY == 0 ? GridX + 1 : 0;

    public string SlotDisplay => IsHotbar ? $"Hotbar #{HotbarSlot}" : $"Bag ({GridX + 1}, {GridY + 1})";

    public Bitmap? IconBitmap => Services.GameIconService.GetItemIcon(PrefabName, DisplayName);
    public bool HasIcon => IconBitmap != null;
}
