using System;

namespace ValheimCharacterApp.Models;

public sealed class SkillItem
{
    public int SkillId { get; set; }
    public string SkillName { get; set; } = string.Empty;
    public string Category { get; set; } = "Combat";
    public float Level { get; set; }
    public float Accumulator { get; set; }

    public const float MinLevel = 0f;
    public const float MaxLevel = 100f;

    public float MinLevelValue => MinLevel;
    public float MaxLevelValue => MaxLevel;

    public int IntLevel => (int)Math.Floor(Level);

    /// <summary>
    /// Skill progress percentage based on official Valheim min (0) to max (100) range.
    /// E.g. Level 11.4 is 11.4%.
    /// </summary>
    public double ProgressPercent => Math.Clamp(Math.Round(Level, 1), 0.0, 100.0);

    public string ProgressDisplay => $"{ProgressPercent:0.0}%";

    /// <summary>
    /// Valheim XP requirement formula to next level: Mathf.Pow(Mathf.Floor(m_level + 1f), 1.5f) * 0.5f + 0.5f
    /// </summary>
    public float NextLevelReq => (float)(Math.Pow(IntLevel + 1, 1.5) * 0.5 + 0.5);

    /// <summary>
    /// Progress percentage towards the next single level (0 to 100%).
    /// </summary>
    public int NextLevelXpPercent
    {
        get
        {
            if (Level >= MaxLevel) return 100;
            float req = NextLevelReq;
            if (req <= 0) return 0;
            return (int)Math.Clamp(Math.Round(Accumulator / req * 100), 0, 100);
        }
    }

    public string NextLevelXpDisplay => Level >= MaxLevel ? "MAX" : $"{NextLevelXpPercent}%";

    public string LevelDisplay => $"{Level:0.0}";

    public string ToolTipText => Level >= MaxLevel
        ? $"{SkillName} (Level {Level:0.0}) - Maximum mastery reached (100)!"
        : $"{SkillName}: Level {Level:0.0} / {MaxLevel:0} ({ProgressDisplay} mastery)\nXP towards Level {IntLevel + 1}: {NextLevelXpPercent}% ({Accumulator:0.#} / {NextLevelReq:0.#} XP)";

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
