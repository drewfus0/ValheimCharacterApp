using System;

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

    public int ProgressPercent => TargetProgress > 0
        ? (int)Math.Clamp(Math.Round(CurrentProgress / TargetProgress * 100), 0, 100)
        : (IsCompleted ? 100 : 0);

    public string ProgressDisplay => TargetProgress > 1
        ? $"{Math.Min(CurrentProgress, TargetProgress):N0} / {TargetProgress:N0}"
        : (IsCompleted ? "Completed" : "Locked");
}
