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

    public string IconRune => Category switch
    {
        "Weapons & Combat" => "⚔️",
        "Magic" => "🔮",
        "Defense & Tactics" => "🛡️",
        "Tools & Gathering" => "⛏️",
        "Movement & Survival" => "🏃",
        "Crafting & Homestead" => "⚒️",
        _ => "ᛟ"
    };

    public string TileBackground => Category switch
    {
        "Weapons & Combat" => "#201215",
        "Magic" => "#1B1226",
        "Defense & Tactics" => "#0F1A26",
        "Tools & Gathering" => "#221A0F",
        "Movement & Survival" => "#10221A",
        "Crafting & Homestead" => "#24160F",
        _ => "#181D26"
    };

    public string TileBorderBrush => Category switch
    {
        "Weapons & Combat" => "#8B2222",
        "Magic" => "#7E22CE",
        "Defense & Tactics" => "#0369A1",
        "Tools & Gathering" => "#B45309",
        "Movement & Survival" => "#047857",
        "Crafting & Homestead" => "#C2410C",
        _ => "#334155"
    };

    public string CategoryAccentColor => Category switch
    {
        "Weapons & Combat" => "#F87171",
        "Magic" => "#C084FC",
        "Defense & Tactics" => "#38BDF8",
        "Tools & Gathering" => "#FBBF24",
        "Movement & Survival" => "#34D399",
        "Crafting & Homestead" => "#FB923C",
        _ => "#4FB4B8"
    };

    public string ProgressBarBrush => Category switch
    {
        "Weapons & Combat" => "#EF4444",
        "Magic" => "#A855F7",
        "Defense & Tactics" => "#0EA5E9",
        "Tools & Gathering" => "#F59E0B",
        "Movement & Survival" => "#10B981",
        "Crafting & Homestead" => "#F97316",
        _ => "#E5A93C"
    };
}
