using System;
using System.Collections.Generic;

namespace ValheimCharacterApp.Models;

public sealed class StationLevelPip
{
    public int LevelNumber { get; set; }
    public bool IsUnlocked { get; set; }
    public string PipIcon => IsUnlocked ? "★" : "☆";
    public string PipColor => IsUnlocked ? "#E5A93C" : "#475569";
    public string PipBackground => IsUnlocked ? "#352712" : "#181F2B";
    public string PipBorder => IsUnlocked ? "#E5A93C" : "#334155";
}

public sealed class CraftingStationItem
{
    public string Name { get; set; } = string.Empty;
    public string RawKey { get; set; } = string.Empty;
    public int Level { get; set; } = 1;
    public int MaxLevel { get; set; } = 1;
    public string IconRune { get; set; } = "⚒️";
    public string Category { get; set; } = "Crafting";

    public bool IsMaxLevel => Level >= MaxLevel;

    public string LevelDisplay => MaxLevel > 1
        ? $"Level {Level} / {MaxLevel}"
        : (Level > 0 ? "Level 1" : "Unlocked");

    public List<StationLevelPip> LevelPips { get; set; } = new();
}
