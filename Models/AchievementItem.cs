using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ValheimCharacterApp.Models;

public sealed class AchievementPartItem
{
    public string Name { get; set; } = string.Empty;
    public string DisplayText { get; set; } = string.Empty;
    public float Current { get; set; }
    public float Target { get; set; }
    public bool IsComplete { get; set; }

    public string BadgeIcon => IsComplete ? "✓" : "✗";
    public string BadgeBackground => IsComplete ? "#143825" : "#381717";
    public string BadgeBorderBrush => IsComplete ? "#22C55E" : "#EF4444";
    public string BadgeForeground => IsComplete ? "#4ADE80" : "#F87171";
}

public sealed partial class AchievementItem : ObservableObject
{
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
    public List<AchievementPartItem> Parts { get; set; } = new();
    public bool HasParts => Parts.Count > 0;
    public bool HasBreakdown => CompletedParts.Count > 0 || RemainingParts.Count > 0;

    public string BreakdownSummary => HasBreakdown
        ? $"Done: {(CompletedParts.Count > 0 ? string.Join(", ", CompletedParts) : "None")} | Left: {(RemainingParts.Count > 0 ? string.Join(", ", RemainingParts) : "None")}"
        : string.Empty;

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
}
