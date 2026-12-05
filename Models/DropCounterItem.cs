using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;

namespace ValheimCharacterApp.Models;

public sealed class DropCounterTierItem
{
    public int Stars { get; init; }
    public string StarDisplay => Stars == 0 ? "0★ Base" : (Stars == 1 ? "1★" : "2★");
    public float FinalChance { get; init; }
    public string ChanceDisplay => $"{FinalChance * 100f:0.##}%";
    public int FirstDropWithin { get; init; }
    public int LongestGap { get; init; }
    public int CounterKey { get; init; }
    public bool IsPrimaryForCounterKey { get; init; }

    public bool IsStarted { get; init; }
    public int SavedCounterValue { get; init; }
    public int KillsRemaining => IsStarted ? Math.Max(SavedCounterValue, 1) : FirstDropWithin;
    public bool IsNextKillGuaranteed => IsStarted && KillsRemaining == 1;
    public bool IsImminent => IsStarted && KillsRemaining <= 5;

    public string CountdownBadgeText => !IsStarted
        ? $"≤ {FirstDropWithin} kills"
        : (IsNextKillGuaranteed ? "⚡ NEXT KILL!" : $"In {KillsRemaining} kills");

    public double CountdownProgressPercent => !IsStarted
        ? 0.0
        : (LongestGap <= 1 ? 100.0 : Math.Clamp((double)(LongestGap - KillsRemaining) / (LongestGap - 1) * 100.0, 6.0, 100.0));

    public IBrush BadgeBackground => !IsStarted
        ? DropCounterItem.CountdownBgUnstarted
        : (IsNextKillGuaranteed ? DropCounterItem.CountdownBgNext : (IsImminent ? DropCounterItem.CountdownBgImminent : DropCounterItem.CountdownBgActive));

    public IBrush BadgeBorderBrush => !IsStarted
        ? DropCounterItem.CountdownBorderUnstarted
        : (IsNextKillGuaranteed ? DropCounterItem.CountdownBorderNext : (IsImminent ? DropCounterItem.CountdownBorderImminent : DropCounterItem.CountdownBorderActive));

    public IBrush BadgeForeground => !IsStarted
        ? DropCounterItem.CountdownFgUnstarted
        : (IsNextKillGuaranteed ? DropCounterItem.CountdownFgNext : (IsImminent ? DropCounterItem.CountdownFgImminent : DropCounterItem.CountdownFgActive));

    public IBrush ProgressBrush => IsNextKillGuaranteed
        ? DropCounterItem.CountdownFgNext
        : (IsImminent ? DropCounterItem.CountdownFgImminent : DropCounterItem.CountdownFgActive);
}

public sealed class DropCounterItem
{
    public string CreaturePrefab { get; init; } = string.Empty;
    public string CreatureName { get; init; } = string.Empty;
    public int Stars { get; init; }
    public int MaxStars { get; init; }
    public string Biome { get; init; } = string.Empty;
    public int BiomeOrder { get; init; }

    public string ItemPrefab { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public string Category { get; init; } = "Trophies";
    public Bitmap? IconBitmap => Services.GameIconService.GetItemIcon(ItemPrefab, ItemName);
    public bool HasIcon => IconBitmap != null;

    public float FinalChance { get; init; }
    public bool ScalesWithStars { get; init; }
    public int CounterKey { get; init; }
    public bool IsPrimaryForCounterKey { get; init; }

    public int FirstDropWithin { get; init; }
    public int LongestGap { get; init; }

    public bool IsStarted { get; init; }
    public int SavedCounterValue { get; init; }
    public int KillsRemaining => IsStarted ? Math.Max(SavedCounterValue, 1) : FirstDropWithin;
    public bool IsNextKillGuaranteed => IsStarted && KillsRemaining == 1;
    public bool IsImminent => IsStarted && KillsRemaining <= 5;

    public string SharedWithSummary { get; init; } = string.Empty;
    public string SharedWithTooltip { get; init; } = string.Empty;
    public bool HasSharedCounters => !string.IsNullOrEmpty(SharedWithSummary);

    // Multi-tier star grouping support
    public IReadOnlyList<DropCounterTierItem> Tiers { get; init; } = Array.Empty<DropCounterTierItem>();
    public bool HasMultipleTiers => Tiers.Count > 1;

    public bool HasNextKill => Tiers.Count > 0 ? Tiers.Any(t => t.IsNextKillGuaranteed) : IsNextKillGuaranteed;
    public bool HasImminent => Tiers.Count > 0 ? Tiers.Any(t => t.IsImminent) : IsImminent;
    public bool HasStarted => Tiers.Count > 0 ? Tiers.Any(t => t.IsStarted) : IsStarted;
    public int BestKillsRemaining => Tiers.Count > 0
        ? Tiers.Where(t => t.IsStarted).Select(t => t.KillsRemaining).DefaultIfEmpty(999).Min()
        : (IsStarted ? KillsRemaining : 999);

    public string StarRangeDisplay => Tiers.Count > 1
        ? $"{Tiers.Min(t => t.Stars)}–{Tiers.Max(t => t.Stars)}★ ({Tiers.Count} tiers)"
        : (Tiers.Count == 1 ? Tiers[0].StarDisplay : StarDisplay);

    public bool HasHeaderStatus => HasNextKill || HasImminent || (HasStarted && Tiers.Count > 1);
    public string HeaderStatusText => HasNextKill
        ? "⚡ NEXT KILL"
        : (HasImminent ? "⚡ IMMINENT" : $"{Tiers.Count(t => t.IsStarted)}/{Tiers.Count} ACTIVE");

    public IBrush HeaderStatusBg => HasNextKill ? CountdownBgNext : (HasImminent ? CountdownBgImminent : CountdownBgActive);
    public IBrush HeaderStatusBorder => HasNextKill ? CountdownBorderNext : (HasImminent ? CountdownBorderImminent : CountdownBorderActive);
    public IBrush HeaderStatusFg => HasNextKill ? CountdownFgNext : (HasImminent ? CountdownFgImminent : CountdownFgActive);

    public string CodeLabel => $"{CreaturePrefab}.{Stars}.{ItemPrefab}";
    public string StarDisplay => Stars == 0 ? "0★ Base" : (Stars == 1 ? "1★" : "2★");
    public string ChanceDisplay => $"{FinalChance * 100f:0.##}%";
    public string ScalingDisplay => ScalesWithStars && MaxStars > 0 ? "×2 per ★" : "Fixed %";

    public string CountdownBadgeText => !IsStarted
        ? $"≤ {FirstDropWithin} kills"
        : (IsNextKillGuaranteed ? "⚡ NEXT KILL!" : $"In {KillsRemaining} kills");

    public string CountdownSubText => !IsStarted
        ? $"Not started • Max gap: {LongestGap}"
        : (IsNextKillGuaranteed
            ? $"Guaranteed drop • Max gap: {LongestGap}"
            : $"Active countdown • Max gap: {LongestGap}");

    public double CountdownProgressPercent => !IsStarted
        ? 0.0
        : (LongestGap <= 1
            ? 100.0
            : Math.Clamp((double)(LongestGap - KillsRemaining) / (LongestGap - 1) * 100.0, 6.0, 100.0));

    public string SearchText { get; init; } = string.Empty;

    public string FullTooltip { get; init; } = string.Empty;

    // Palettes for CategoryFilterChip & Card Chrome
    internal static readonly IBrush BgTrophies = new ImmutableSolidColorBrush(Color.Parse("#221A0F"));
    internal static readonly IBrush BgMoulds = new ImmutableSolidColorBrush(Color.Parse("#0F1D2A"));
    internal static readonly IBrush BgGems = new ImmutableSolidColorBrush(Color.Parse("#1F1329"));
    internal static readonly IBrush BgMaterials = new ImmutableSolidColorBrush(Color.Parse("#10221A"));
    internal static readonly IBrush BgNextKill = new ImmutableSolidColorBrush(Color.Parse("#11291D"));

    internal static readonly IBrush BorderTrophies = new ImmutableSolidColorBrush(Color.Parse("#B45309"));
    internal static readonly IBrush BorderMoulds = new ImmutableSolidColorBrush(Color.Parse("#0284C7"));
    internal static readonly IBrush BorderGems = new ImmutableSolidColorBrush(Color.Parse("#7E22CE"));
    internal static readonly IBrush BorderMaterials = new ImmutableSolidColorBrush(Color.Parse("#047857"));
    internal static readonly IBrush BorderNextKill = new ImmutableSolidColorBrush(Color.Parse("#22C55E"));

    internal static readonly IBrush AccentTrophies = new ImmutableSolidColorBrush(Color.Parse("#FBBF24"));
    internal static readonly IBrush AccentMoulds = new ImmutableSolidColorBrush(Color.Parse("#38BDF8"));
    internal static readonly IBrush AccentGems = new ImmutableSolidColorBrush(Color.Parse("#E879F9"));
    internal static readonly IBrush AccentMaterials = new ImmutableSolidColorBrush(Color.Parse("#34D399"));

    internal static readonly IBrush CountdownBgNext = new ImmutableSolidColorBrush(Color.Parse("#143D28"));
    internal static readonly IBrush CountdownBorderNext = new ImmutableSolidColorBrush(Color.Parse("#22C55E"));
    internal static readonly IBrush CountdownFgNext = new ImmutableSolidColorBrush(Color.Parse("#4ADE80"));

    internal static readonly IBrush CountdownBgImminent = new ImmutableSolidColorBrush(Color.Parse("#2E2310"));
    internal static readonly IBrush CountdownBorderImminent = new ImmutableSolidColorBrush(Color.Parse("#F59E0B"));
    internal static readonly IBrush CountdownFgImminent = new ImmutableSolidColorBrush(Color.Parse("#FBBF24"));

    internal static readonly IBrush CountdownBgActive = new ImmutableSolidColorBrush(Color.Parse("#12263A"));
    internal static readonly IBrush CountdownBorderActive = new ImmutableSolidColorBrush(Color.Parse("#0284C7"));
    internal static readonly IBrush CountdownFgActive = new ImmutableSolidColorBrush(Color.Parse("#38BDF8"));

    internal static readonly IBrush CountdownBgUnstarted = new ImmutableSolidColorBrush(Color.Parse("#18202C"));
    internal static readonly IBrush CountdownBorderUnstarted = new ImmutableSolidColorBrush(Color.Parse("#334155"));
    internal static readonly IBrush CountdownFgUnstarted = new ImmutableSolidColorBrush(Color.Parse("#94A3B8"));

    public static (string Rune, IBrush Background, IBrush Border, IBrush Accent) GetCategoryPalette(string category) => category switch
    {
        "Trophies" => ("🏆", BgTrophies, BorderTrophies, AccentTrophies),
        "Moulds & Keys" => ("🗝️", BgMoulds, BorderMoulds, AccentMoulds),
        "Gems & Treasure" => ("💎", BgGems, BorderGems, AccentGems),
        _ => ("🥩", BgMaterials, BorderMaterials, AccentMaterials)
    };

    public string CategoryRune => Category switch
    {
        "Trophies" => "🏆",
        "Moulds & Keys" => "🗝️",
        "Gems & Treasure" => "💎",
        _ => "🥩"
    };

    public IBrush TileBackground => HasNextKill ? BgNextKill : Category switch
    {
        "Trophies" => BgTrophies,
        "Moulds & Keys" => BgMoulds,
        "Gems & Treasure" => BgGems,
        _ => BgMaterials
    };

    public IBrush TileBorderBrush => HasNextKill ? BorderNextKill : (HasImminent ? CountdownBorderImminent : Category switch
    {
        "Trophies" => BorderTrophies,
        "Moulds & Keys" => BorderMoulds,
        "Gems & Treasure" => BorderGems,
        _ => BorderMaterials
    });

    public IBrush CategoryAccentColor => Category switch
    {
        "Trophies" => AccentTrophies,
        "Moulds & Keys" => AccentMoulds,
        "Gems & Treasure" => AccentGems,
        _ => AccentMaterials
    };

    public IBrush CountdownBackground => !IsStarted
        ? CountdownBgUnstarted
        : (IsNextKillGuaranteed ? CountdownBgNext : (IsImminent ? CountdownBgImminent : CountdownBgActive));

    public IBrush CountdownBorderBrush => !IsStarted
        ? CountdownBorderUnstarted
        : (IsNextKillGuaranteed ? CountdownBorderNext : (IsImminent ? CountdownBorderImminent : CountdownBorderActive));

    public IBrush CountdownForeground => !IsStarted
        ? CountdownFgUnstarted
        : (IsNextKillGuaranteed ? CountdownFgNext : (IsImminent ? CountdownFgImminent : CountdownFgActive));

    public IBrush ProgressBrush => IsNextKillGuaranteed
        ? CountdownFgNext
        : (IsImminent ? CountdownFgImminent : CountdownFgActive);
}
