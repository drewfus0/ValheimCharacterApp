using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ValheimCharacterApp.Models;

public sealed class AchievementPartItem
{
    public string Name { get; set; } = string.Empty;
    public string DisplayText { get; set; } = string.Empty;
    public string Biome { get; set; } = string.Empty;
    public string TooltipText { get; set; } = string.Empty;
    public float Current { get; set; }
    public float Target { get; set; }
    public bool IsComplete { get; set; }

    public bool HasTooltip => !string.IsNullOrEmpty(TooltipText);
    public string BadgeIcon => IsComplete ? "✓" : "✗";
    public string BadgeBackground => IsComplete ? "#143825" : "#381717";
    public string BadgeBorderBrush => IsComplete ? "#22C55E" : "#EF4444";
    public string BadgeForeground => IsComplete ? "#4ADE80" : "#F87171";
}

public sealed partial class AchievementItem : ObservableObject
{
    public const int InlinePartPreviewLimit = 24;

    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "Milestone";
    public bool IsHidden { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBlurred))]
    [NotifyPropertyChangedFor(nameof(CardIcon))]
    [NotifyPropertyChangedFor(nameof(RevealButtonIcon))]
    [NotifyPropertyChangedFor(nameof(RevealButtonText))]
    [NotifyPropertyChangedFor(nameof(RevealButtonBackground))]
    [NotifyPropertyChangedFor(nameof(RevealButtonForeground))]
    [NotifyPropertyChangedFor(nameof(IconOpacity))]
    private bool _isLockedRevealed;

    [RelayCommand]
    private void ToggleReveal()
    {
        IsLockedRevealed = !IsLockedRevealed;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayedParts))]
    [NotifyPropertyChangedFor(nameof(ExpandPartsButtonText))]
    private bool _isPartsExpanded;

    [RelayCommand]
    private void TogglePartsExpanded()
    {
        IsPartsExpanded = !IsPartsExpanded;
    }

    public float CurrentProgress { get; set; }
    public float TargetProgress { get; set; } = 1f;
    public bool IsCompleted => CurrentProgress >= TargetProgress;

    public Avalonia.Media.Imaging.Bitmap? IconBitmap => Services.AchievementIconService.GetIcon(Id);
    public bool HasIcon => IconBitmap != null;
    public double IconOpacity => IsCompleted ? 1.0 : (IsLockedRevealed ? 0.9 : 0.72);
    public string IconBorderBrush => IsCompleted ? "#E5A93C" : (HasParts && ProgressPercent > 0 ? "#0284C7" : "#2E3848");

    public bool IsBlurred => IsHidden && !IsCompleted && !IsLockedRevealed;
    public string CardIcon => (IsHidden && !IsCompleted && !IsLockedRevealed) ? "🔒" : "★";
    public string RevealButtonIcon => IsLockedRevealed ? "🔓" : "👁";
    public string RevealButtonText => IsLockedRevealed ? "Locked Revealed" : "Reveal";
    public string RevealButtonBackground => IsLockedRevealed ? "#2B1D38" : "#192434";
    public string RevealButtonForeground => IsLockedRevealed ? "#C084FC" : "#60A5FA";

    public List<string> CompletedParts { get; set; } = new();
    public List<string> RemainingParts { get; set; } = new();

    private List<AchievementPartItem> _parts = new();
    private List<AchievementPartItem>? _collapsedPreviewParts;

    public List<AchievementPartItem> Parts
    {
        get => _parts;
        set
        {
            _parts = value;
            _collapsedPreviewParts = value.Count > InlinePartPreviewLimit
                ? value.Take(InlinePartPreviewLimit).ToList()
                : value;
        }
    }

    public IReadOnlyList<AchievementPartItem> DisplayedParts =>
        (!HasExpandableParts || IsPartsExpanded)
            ? _parts
            : (_collapsedPreviewParts ?? _parts);

    public bool HasParts => _parts.Count > 0;
    public bool HasExpandableParts => _parts.Count > InlinePartPreviewLimit;

    public string ExpandPartsButtonText => IsPartsExpanded
        ? $"▲ Collapse checklist ({_parts.Count} total)"
        : $"▼ Show all {_parts.Count} items ({RemainingParts.Count} missing, {CompletedParts.Count} done)";

    public bool HasBreakdown => CompletedParts.Count > 0 || RemainingParts.Count > 0;

    public string BreakdownSummary => HasBreakdown
        ? $"Done: {(CompletedParts.Count > 0 ? string.Join(", ", CompletedParts) : "None")} | Left: {(RemainingParts.Count > 0 ? string.Join(", ", RemainingParts) : "None")}"
        : string.Empty;

    public string SearchBlob { get; set; } = string.Empty;

    public int ProgressPercent => TargetProgress > 0
        ? (int)Math.Clamp(Math.Round(CurrentProgress / TargetProgress * 100), 0, 100)
        : (IsCompleted ? 100 : 0);

    public string ProgressDisplay => TargetProgress > 1
        ? $"{Math.Min(CurrentProgress, TargetProgress):N0} / {TargetProgress:N0} ({Math.Max(0, TargetProgress - CurrentProgress):N0} remaining)"
        : (IsCompleted ? "Completed" : "Locked");

    public string StatusBadge => IsCompleted ? "COMPLETED" : "IN PROGRESS";
    public string StatusBadgeBg => IsCompleted ? "#1E3A2F" : "#2E2616";
    public string StatusBadgeFg => IsCompleted ? "#34D399" : "#F59E0B";

    public string SecretBadgeBg => "#381734";
    public string SecretBadgeFg => "#F472B6";

    // Cached immutable brushes per category to match toggleable category filter chips
    private static readonly IBrush BgBosses = new ImmutableSolidColorBrush(Color.Parse("#221A0F"));
    private static readonly IBrush BgCombat = new ImmutableSolidColorBrush(Color.Parse("#201215"));
    private static readonly IBrush BgCrafting = new ImmutableSolidColorBrush(Color.Parse("#24160F"));
    private static readonly IBrush BgExplore = new ImmutableSolidColorBrush(Color.Parse("#0F1A26"));
    private static readonly IBrush BgMortality = new ImmutableSolidColorBrush(Color.Parse("#1E1224"));
    private static readonly IBrush BgMilestone = new ImmutableSolidColorBrush(Color.Parse("#10221A"));

    private static readonly IBrush BorderBosses = new ImmutableSolidColorBrush(Color.Parse("#B45309"));
    private static readonly IBrush BorderCombat = new ImmutableSolidColorBrush(Color.Parse("#8B2222"));
    private static readonly IBrush BorderCrafting = new ImmutableSolidColorBrush(Color.Parse("#C2410C"));
    private static readonly IBrush BorderExplore = new ImmutableSolidColorBrush(Color.Parse("#0369A1"));
    private static readonly IBrush BorderMortality = new ImmutableSolidColorBrush(Color.Parse("#6B21A8"));
    private static readonly IBrush BorderMilestone = new ImmutableSolidColorBrush(Color.Parse("#047857"));

    private static readonly IBrush AccentBosses = new ImmutableSolidColorBrush(Color.Parse("#FBBF24"));
    private static readonly IBrush AccentCombat = new ImmutableSolidColorBrush(Color.Parse("#F87171"));
    private static readonly IBrush AccentCrafting = new ImmutableSolidColorBrush(Color.Parse("#FB923C"));
    private static readonly IBrush AccentExplore = new ImmutableSolidColorBrush(Color.Parse("#38BDF8"));
    private static readonly IBrush AccentMortality = new ImmutableSolidColorBrush(Color.Parse("#E879F9"));
    private static readonly IBrush AccentMilestone = new ImmutableSolidColorBrush(Color.Parse("#34D399"));

    public static (string Rune, IBrush Background, IBrush Border, IBrush Accent) GetCategoryPalette(string category) => category switch
    {
        "Bosses & Biomes" => ("👑", BgBosses, BorderBosses, AccentBosses),
        "Survival & Combat" => ("⚔️", BgCombat, BorderCombat, AccentCombat),
        "Building & Crafting" => ("🔨", BgCrafting, BorderCrafting, AccentCrafting),
        "Exploration & Travel" => ("🧭", BgExplore, BorderExplore, AccentExplore),
        "Mortality" => ("⚰️", BgMortality, BorderMortality, AccentMortality),
        _ => ("🏆", BgMilestone, BorderMilestone, AccentMilestone)
    };

    public string CategoryRune => Category switch
    {
        "Bosses & Biomes" => "👑",
        "Survival & Combat" => "⚔️",
        "Building & Crafting" => "🔨",
        "Exploration & Travel" => "🧭",
        "Mortality" => "⚰️",
        _ => "🏆"
    };

    public IBrush TileBackground => Category switch
    {
        "Bosses & Biomes" => BgBosses,
        "Survival & Combat" => BgCombat,
        "Building & Crafting" => BgCrafting,
        "Exploration & Travel" => BgExplore,
        "Mortality" => BgMortality,
        _ => BgMilestone
    };

    public IBrush TileBorderBrush => Category switch
    {
        "Bosses & Biomes" => BorderBosses,
        "Survival & Combat" => BorderCombat,
        "Building & Crafting" => BorderCrafting,
        "Exploration & Travel" => BorderExplore,
        "Mortality" => BorderMortality,
        _ => BorderMilestone
    };

    public IBrush CategoryAccentColor => Category switch
    {
        "Bosses & Biomes" => AccentBosses,
        "Survival & Combat" => AccentCombat,
        "Building & Crafting" => AccentCrafting,
        "Exploration & Travel" => AccentExplore,
        "Mortality" => AccentMortality,
        _ => AccentMilestone
    };
}
