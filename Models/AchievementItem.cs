using System;
using System.Collections.Generic;

namespace ValheimCharacterApp.Models;

public sealed class AchievementItem
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "Milestone";

    public float CurrentProgress { get; set; }
    public float TargetProgress { get; set; } = 1f;
    public bool IsCompleted => CurrentProgress >= TargetProgress;

    public List<string> CompletedParts { get; set; } = new();
    public List<string> RemainingParts { get; set; } = new();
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
}
