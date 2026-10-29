using System;
using System.Collections.Generic;
using System.Text;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace ValheimCharacterApp.Models;

public sealed class DifficultyValueEntry
{
    public int DifficultyIndex { get; set; }
    public string DifficultyName { get; set; } = string.Empty;
    public float RawValue { get; set; }
    public string FormattedValue { get; set; } = string.Empty;
    public string DisplayText => $"{DifficultyName}: {FormattedValue}";
}

public sealed class StatItem
{
    // Cached immutable brushes per category to avoid hex parsing & allocations during UI virtualization
    private static readonly IBrush BgCombat = new ImmutableSolidColorBrush(Color.Parse("#201215"));
    private static readonly IBrush BgMortality = new ImmutableSolidColorBrush(Color.Parse("#1E1224"));
    private static readonly IBrush BgExplore = new ImmutableSolidColorBrush(Color.Parse("#0F1A26"));
    private static readonly IBrush BgCraft = new ImmutableSolidColorBrush(Color.Parse("#24160F"));
    private static readonly IBrush BgGather = new ImmutableSolidColorBrush(Color.Parse("#10221A"));
    private static readonly IBrush BgFood = new ImmutableSolidColorBrush(Color.Parse("#221A0F"));
    private static readonly IBrush BgDefault = new ImmutableSolidColorBrush(Color.Parse("#181D26"));

    private static readonly IBrush BorderCombat = new ImmutableSolidColorBrush(Color.Parse("#8B2222"));
    private static readonly IBrush BorderEnemyKills = new ImmutableSolidColorBrush(Color.Parse("#991B1B"));
    private static readonly IBrush BorderMortality = new ImmutableSolidColorBrush(Color.Parse("#6B21A8"));
    private static readonly IBrush BorderExplore = new ImmutableSolidColorBrush(Color.Parse("#0369A1"));
    private static readonly IBrush BorderCraft = new ImmutableSolidColorBrush(Color.Parse("#C2410C"));
    private static readonly IBrush BorderPieces = new ImmutableSolidColorBrush(Color.Parse("#B45309"));
    private static readonly IBrush BorderGather = new ImmutableSolidColorBrush(Color.Parse("#047857"));
    private static readonly IBrush BorderFood = new ImmutableSolidColorBrush(Color.Parse("#D97706"));
    private static readonly IBrush BorderPickup = new ImmutableSolidColorBrush(Color.Parse("#0284C7"));
    private static readonly IBrush BorderDefault = new ImmutableSolidColorBrush(Color.Parse("#334155"));

    private static readonly IBrush AccentCombat = new ImmutableSolidColorBrush(Color.Parse("#F87171"));
    private static readonly IBrush AccentEnemyKills = new ImmutableSolidColorBrush(Color.Parse("#EF4444"));
    private static readonly IBrush AccentMortality = new ImmutableSolidColorBrush(Color.Parse("#E879F9"));
    private static readonly IBrush AccentExplore = new ImmutableSolidColorBrush(Color.Parse("#38BDF8"));
    private static readonly IBrush AccentCraft = new ImmutableSolidColorBrush(Color.Parse("#FB923C"));
    private static readonly IBrush AccentYellow = new ImmutableSolidColorBrush(Color.Parse("#FBBF24"));
    private static readonly IBrush AccentGather = new ImmutableSolidColorBrush(Color.Parse("#34D399"));
    private static readonly IBrush AccentDefault = new ImmutableSolidColorBrush(Color.Parse("#94A3B8"));

    private static readonly IBrush ValCombat = new ImmutableSolidColorBrush(Color.Parse("#FCA5A5"));
    private static readonly IBrush ValMortality = new ImmutableSolidColorBrush(Color.Parse("#F0ABFC"));
    private static readonly IBrush ValExplore = new ImmutableSolidColorBrush(Color.Parse("#BAE6FD"));
    private static readonly IBrush ValCraft = new ImmutableSolidColorBrush(Color.Parse("#FED7AA"));
    private static readonly IBrush ValPieces = new ImmutableSolidColorBrush(Color.Parse("#FEF08A"));
    private static readonly IBrush ValGather = new ImmutableSolidColorBrush(Color.Parse("#A7F3D0"));
    private static readonly IBrush ValFood = new ImmutableSolidColorBrush(Color.Parse("#FDE68A"));
    private static readonly IBrush ValDefault = new ImmutableSolidColorBrush(Color.Parse("#F7CA6D"));

    private string? _allValuesTooltipText;
    private string? _moreIndicatorText;

    public int DifficultyIndex { get; set; }
    public string DifficultyName { get; set; } = "Default";
    public string DifficultySummary { get; set; } = string.Empty;
    public string DifficultyDisplay => !string.IsNullOrEmpty(DifficultySummary) ? DifficultySummary : DifficultyName;
    public string Category { get; set; } = "General";
    public int CategorySortOrder { get; set; } = 12;
    public string Name { get; set; } = string.Empty;
    public float RawValue { get; set; }
    public string FormattedValue { get; set; } = string.Empty;

    /// <summary>
    /// Pre-indexed composite text for fast zero-allocation search filtering.
    /// </summary>
    public string SearchText { get; set; } = string.Empty;

    // Multi-value breakdown across difficulties (top 3 rendered directly without nested ItemsControl)
    public List<DifficultyValueEntry> DisplayValues { get; set; } = new();
    public List<DifficultyValueEntry> AllValues { get; set; } = new();

    public DifficultyValueEntry? Entry0 => DisplayValues.Count > 0 ? DisplayValues[0] : null;
    public DifficultyValueEntry? Entry1 => DisplayValues.Count > 1 ? DisplayValues[1] : null;
    public DifficultyValueEntry? Entry2 => DisplayValues.Count > 2 ? DisplayValues[2] : null;
    public bool HasEntry1 => DisplayValues.Count > 1;
    public bool HasEntry2 => DisplayValues.Count > 2;

    public bool HasMoreThanThree => AllValues.Count > 3 && DisplayValues.Count < AllValues.Count;
    public int AdditionalCount => Math.Max(0, AllValues.Count - DisplayValues.Count);
    public string MoreIndicatorText => _moreIndicatorText ??= $"+{AdditionalCount} more...";

    public string AllValuesTooltipText
    {
        get => _allValuesTooltipText ??= BuildTooltipText();
        set => _allValuesTooltipText = value;
    }

    private string BuildTooltipText()
    {
        if (AllValues.Count <= 1)
        {
            return $"{Name} ({Category})\n{DifficultyName}: {FormattedValue}";
        }

        var sb = new StringBuilder(256);
        sb.Append("All ").Append(AllValues.Count).Append(" Difficulty Values for ")
          .Append(Name).Append(" (").Append(Category).AppendLine("):");

        for (int i = 0; i < AllValues.Count; i++)
        {
            var entry = AllValues[i];
            sb.Append("• ").Append(entry.DifficultyName).Append(": ").Append(entry.FormattedValue);
            if (i < AllValues.Count - 1)
            {
                sb.AppendLine();
            }
        }

        return sb.ToString();
    }

    public bool MatchesQuery(string query, string[]? tokens)
    {
        string haystack = SearchText;
        if (tokens == null)
        {
            return haystack.Contains(query, StringComparison.OrdinalIgnoreCase);
        }

        for (int i = 0; i < tokens.Length; i++)
        {
            if (!haystack.Contains(tokens[i], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    public static (string Rune, IBrush Background, IBrush Border, IBrush Accent) GetCategoryPalette(string category) => category switch
    {
        "Combat" => ("⚔️", BgCombat, BorderCombat, AccentCombat),
        "Enemy Kills" => ("💀", BgCombat, BorderEnemyKills, AccentEnemyKills),
        "Mortality" => ("⚰️", BgMortality, BorderMortality, AccentMortality),
        "Exploration & Travel" => ("🧭", BgExplore, BorderExplore, AccentExplore),
        "Crafting & Building" => ("🔨", BgCraft, BorderCraft, AccentCraft),
        "Items Crafted" => ("⚒️", BgCraft, BorderCraft, AccentCraft),
        "Building Pieces" => ("🧱", BgCraft, BorderPieces, AccentYellow),
        "Gathering & Agriculture" => ("🌾", BgGather, BorderGather, AccentGather),
        "Harvested & Foraged" => ("🍄", BgGather, BorderGather, AccentGather),
        "Food Consumed" => ("🍲", BgFood, BorderFood, AccentYellow),
        "Items Picked Up" => ("🎒", BgExplore, BorderPickup, AccentExplore),
        _ => ("📜", BgDefault, BorderDefault, AccentDefault)
    };

    public string CategoryRune => Category switch
    {
        "Combat" => "⚔️",
        "Enemy Kills" => "💀",
        "Mortality" => "⚰️",
        "Exploration & Travel" => "🧭",
        "Crafting & Building" => "🔨",
        "Items Crafted" => "⚒️",
        "Building Pieces" => "🧱",
        "Gathering & Agriculture" => "🌾",
        "Harvested & Foraged" => "🍄",
        "Food Consumed" => "🍲",
        "Items Picked Up" => "🎒",
        _ => "📜"
    };

    public IBrush TileBackground => Category switch
    {
        "Combat" or "Enemy Kills" => BgCombat,
        "Mortality" => BgMortality,
        "Exploration & Travel" or "Items Picked Up" => BgExplore,
        "Crafting & Building" or "Items Crafted" or "Building Pieces" => BgCraft,
        "Gathering & Agriculture" or "Harvested & Foraged" => BgGather,
        "Food Consumed" => BgFood,
        _ => BgDefault
    };

    public IBrush TileBorderBrush => Category switch
    {
        "Combat" => BorderCombat,
        "Enemy Kills" => BorderEnemyKills,
        "Mortality" => BorderMortality,
        "Exploration & Travel" => BorderExplore,
        "Crafting & Building" or "Items Crafted" => BorderCraft,
        "Building Pieces" => BorderPieces,
        "Gathering & Agriculture" or "Harvested & Foraged" => BorderGather,
        "Food Consumed" => BorderFood,
        "Items Picked Up" => BorderPickup,
        _ => BorderDefault
    };

    public IBrush CategoryAccentColor => Category switch
    {
        "Combat" => AccentCombat,
        "Enemy Kills" => AccentEnemyKills,
        "Mortality" => AccentMortality,
        "Exploration & Travel" => AccentExplore,
        "Crafting & Building" or "Items Crafted" => AccentCraft,
        "Building Pieces" => AccentYellow,
        "Gathering & Agriculture" or "Harvested & Foraged" => AccentGather,
        "Food Consumed" => AccentYellow,
        "Items Picked Up" => AccentExplore,
        _ => AccentDefault
    };

    public IBrush ValueColor => Category switch
    {
        "Combat" or "Enemy Kills" => ValCombat,
        "Mortality" => ValMortality,
        "Exploration & Travel" or "Items Picked Up" => ValExplore,
        "Crafting & Building" or "Items Crafted" => ValCraft,
        "Building Pieces" => ValPieces,
        "Gathering & Agriculture" or "Harvested & Foraged" => ValGather,
        "Food Consumed" => ValFood,
        _ => ValDefault
    };
}
