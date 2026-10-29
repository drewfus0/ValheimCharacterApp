using System;
using System.Collections.Generic;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace ValheimCharacterApp.Models;

public sealed class StationLevelPip
{
    private static readonly IBrush UnlockedFg = new ImmutableSolidColorBrush(Color.Parse("#E5A93C"));
    private static readonly IBrush LockedFg = new ImmutableSolidColorBrush(Color.Parse("#475569"));
    private static readonly IBrush UnlockedBg = new ImmutableSolidColorBrush(Color.Parse("#352712"));
    private static readonly IBrush LockedBg = new ImmutableSolidColorBrush(Color.Parse("#181F2B"));
    private static readonly IBrush UnlockedBorder = new ImmutableSolidColorBrush(Color.Parse("#E5A93C"));
    private static readonly IBrush LockedBorder = new ImmutableSolidColorBrush(Color.Parse("#334155"));

    public int LevelNumber { get; set; }
    public bool IsUnlocked { get; set; }
    public string PipIcon => IsUnlocked ? "★" : "☆";
    public IBrush PipColor => IsUnlocked ? UnlockedFg : LockedFg;
    public IBrush PipBackground => IsUnlocked ? UnlockedBg : LockedBg;
    public IBrush PipBorder => IsUnlocked ? UnlockedBorder : LockedBorder;
    public string PipTooltip => IsUnlocked
        ? $"Level {LevelNumber} (Unlocked)"
        : $"Level {LevelNumber} (Locked)";
}

public sealed class CraftingStationItem
{
    public string Name { get; set; } = string.Empty;
    public string RawKey { get; set; } = string.Empty;
    public int Level { get; set; } = 1;
    public int MaxLevel { get; set; } = 1;
    public string IconRune { get; set; } = "⚒️";
    public string Category { get; set; } = "Crafting";

    public int EffectiveMaxLevel => Math.Max(MaxLevel, Level);

    public bool IsMaxLevel => Level >= EffectiveMaxLevel;

    public string LevelDisplay => Level > 0
        ? $"Level {Level} / {EffectiveMaxLevel}"
        : "Unlocked";

    public List<StationLevelPip> LevelPips { get; set; } = new();
}
