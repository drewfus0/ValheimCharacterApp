using System;

namespace ValheimCharacterApp.Models;

public sealed class SkillItem
{
    public int SkillId { get; set; }
    public string SkillName { get; set; } = string.Empty;
    public string Category { get; set; } = "Combat";
    public float Level { get; set; }
    public float Accumulator { get; set; }

    public int IntLevel => (int)Math.Floor(Level);
    public int ProgressPercent
    {
        get
        {
            // Valheim XP formula to next level: Math.Pow(level + 1, 1.5) * 0.5 + 0.5
            float nextLevelReq = (float)(Math.Pow(IntLevel + 1, 1.5) * 0.5 + 0.5);
            if (nextLevelReq <= 0) return 0;
            return (int)Math.Clamp(Math.Round(Accumulator / nextLevelReq * 100), 0, 100);
        }
    }

    public string LevelDisplay => $"{Level:0.0}";
    public string ProgressDisplay => $"{ProgressPercent}%";
}
