using System.Collections.Generic;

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
    public int DifficultyIndex { get; set; }
    public string DifficultyName { get; set; } = "Default";
    public string DifficultySummary { get; set; } = string.Empty;
    public string DifficultyDisplay => !string.IsNullOrEmpty(DifficultySummary) ? DifficultySummary : DifficultyName;
    public string Category { get; set; } = "General";
    public string Name { get; set; } = string.Empty;
    public float RawValue { get; set; }
    public string FormattedValue { get; set; } = string.Empty;

    // Multi-value breakdown across difficulties
    public List<DifficultyValueEntry> DisplayValues { get; set; } = new();
    public List<DifficultyValueEntry> AllValues { get; set; } = new();
    public bool HasMoreThanThree => AllValues.Count > 3 && DisplayValues.Count < AllValues.Count;
    public int AdditionalCount => System.Math.Max(0, AllValues.Count - DisplayValues.Count);
    public string MoreIndicatorText => $"+{AdditionalCount} more...";
    public string AllValuesTooltipText { get; set; } = string.Empty;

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

    public string TileBackground => Category switch
    {
        "Combat" or "Enemy Kills" => "#201215",
        "Mortality" => "#1E1224",
        "Exploration & Travel" or "Items Picked Up" => "#0F1A26",
        "Crafting & Building" or "Items Crafted" or "Building Pieces" => "#24160F",
        "Gathering & Agriculture" or "Harvested & Foraged" => "#10221A",
        "Food Consumed" => "#221A0F",
        _ => "#181D26"
    };

    public string TileBorderBrush => Category switch
    {
        "Combat" => "#8B2222",
        "Enemy Kills" => "#991B1B",
        "Mortality" => "#6B21A8",
        "Exploration & Travel" => "#0369A1",
        "Crafting & Building" or "Items Crafted" => "#C2410C",
        "Building Pieces" => "#B45309",
        "Gathering & Agriculture" or "Harvested & Foraged" => "#047857",
        "Food Consumed" => "#D97706",
        "Items Picked Up" => "#0284C7",
        _ => "#334155"
    };

    public string CategoryAccentColor => Category switch
    {
        "Combat" => "#F87171",
        "Enemy Kills" => "#EF4444",
        "Mortality" => "#E879F9",
        "Exploration & Travel" => "#38BDF8",
        "Crafting & Building" or "Items Crafted" => "#FB923C",
        "Building Pieces" => "#FBBF24",
        "Gathering & Agriculture" or "Harvested & Foraged" => "#34D399",
        "Food Consumed" => "#FBBF24",
        "Items Picked Up" => "#38BDF8",
        _ => "#94A3B8"
    };

    public string ValueColor => Category switch
    {
        "Combat" or "Enemy Kills" => "#FCA5A5",
        "Mortality" => "#F0ABFC",
        "Exploration & Travel" or "Items Picked Up" => "#BAE6FD",
        "Crafting & Building" or "Items Crafted" => "#FED7AA",
        "Building Pieces" => "#FEF08A",
        "Gathering & Agriculture" or "Harvested & Foraged" => "#A7F3D0",
        "Food Consumed" => "#FDE68A",
        _ => "#F7CA6D"
    };
}
