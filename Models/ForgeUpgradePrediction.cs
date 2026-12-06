using System.Collections.Generic;
using Avalonia.Media.Imaging;

namespace ValheimCharacterApp.Models;

public sealed class ForgeUpgradeStep
{
    public int TargetQuality { get; init; }
    public float Roll { get; init; }
    public bool Succeeded { get; init; }
    public bool Broke { get; init; }
    public bool UsedSavedSeed { get; init; }

    public string StepBadge => Succeeded
        ? $"★{TargetQuality} ✓ ({Roll:0.00})"
        : (Broke ? $"★{TargetQuality} ✗ Breaks ({Roll:0.00})" : $"★{TargetQuality} ↓ ({Roll:0.00})");

    public string BadgeBg => Succeeded ? "#143825" : "#381717";
    public string BadgeBorder => Succeeded ? "#22C55E" : "#EF4444";
    public string BadgeFg => Succeeded ? "#4ADE80" : "#F87171";
    public string SeedOriginTooltip => UsedSavedSeed
        ? $"Roll {Roll:0.0000} (from saved Forge of Potential seed in .fch)"
        : $"Roll {Roll:0.0000} (derived from character creation date + item prefab + quality {TargetQuality})";
}

public sealed class ForgeUpgradePrediction
{
    public string PrefabName { get; init; } = string.Empty;
    public int StartingQuality { get; init; }
    public int SafeUpgradesCount { get; init; }
    public int PeakQuality => StartingQuality + SafeUpgradesCount;
    public int? BreaksAtQuality { get; init; }
    public bool HasAnySavedSeed { get; init; }
    public bool IsSupportedSaveVersion { get; init; }
    public List<ForgeUpgradeStep> Steps { get; init; } = new();

    public string RequiredIdolPrefab { get; init; } = string.Empty;
    public string RequiredIdolName { get; init; } = string.Empty;
    public int RequiredIdolAmount { get; init; } = 1;
    public int InBagIdolCount { get; init; }

    public bool HasRequiredIdol => !string.IsNullOrEmpty(RequiredIdolName);
    public Bitmap? IdolIconBitmap => Services.GameIconService.GetItemIcon(RequiredIdolPrefab, RequiredIdolName);
    public bool HasIdolIcon => IdolIconBitmap != null;
    public bool HasEnoughIdols => InBagIdolCount >= RequiredIdolAmount;
    public string IdolBagSummary => InBagIdolCount > 0 ? $"🎒 {InBagIdolCount:N0} in bag" : "0 in bag";
    public string IdolBagFg => HasEnoughIdols ? "#4ADE80" : "#94A3B8";
    public string IdolBagBg => HasEnoughIdols ? "#143825" : "#1E2532";
    public string IdolBagBorder => HasEnoughIdols ? "#22C55E" : "#334155";

    public string Headline => !IsSupportedSaveVersion
        ? "Requires Valheim 1.0.20+ save (PlayerData v34)"
        : SafeUpgradesCount switch
        {
            0 => BreaksAtQuality.HasValue
                ? $"0 safe upgrades — breaks attempting ★{BreaksAtQuality}"
                : "0 upgrades predicted",
            1 => $"1 safe upgrade → reaches ★{PeakQuality} (breaks at ★{BreaksAtQuality})",
            _ => $"{SafeUpgradesCount} safe upgrades → reaches ★{PeakQuality} (breaks at ★{BreaksAtQuality})"
        };

    public string HeadlineBrush => SafeUpgradesCount >= 3 ? "#4ADE80" : (SafeUpgradesCount >= 1 ? "#FBBF24" : "#F87171");
    public string SeedSourceNote => HasAnySavedSeed
        ? "Replayed using saved Forge seed(s) + character creation date (1.0.30+)"
        : "Replayed deterministically from character creation date (1.0.30+)";
}
