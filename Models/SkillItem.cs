using System;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace ValheimCharacterApp.Models;

public sealed class SkillItem
{
    private static readonly IBrush BgCombat = new ImmutableSolidColorBrush(Color.Parse("#201215"));
    private static readonly IBrush BgMagic = new ImmutableSolidColorBrush(Color.Parse("#1B1226"));
    private static readonly IBrush BgDefense = new ImmutableSolidColorBrush(Color.Parse("#0F1A26"));
    private static readonly IBrush BgTools = new ImmutableSolidColorBrush(Color.Parse("#221A0F"));
    private static readonly IBrush BgMovement = new ImmutableSolidColorBrush(Color.Parse("#10221A"));
    private static readonly IBrush BgCrafting = new ImmutableSolidColorBrush(Color.Parse("#24160F"));
    private static readonly IBrush BgDefault = new ImmutableSolidColorBrush(Color.Parse("#181D26"));

    private static readonly IBrush BorderCombat = new ImmutableSolidColorBrush(Color.Parse("#8B2222"));
    private static readonly IBrush BorderMagic = new ImmutableSolidColorBrush(Color.Parse("#7E22CE"));
    private static readonly IBrush BorderDefense = new ImmutableSolidColorBrush(Color.Parse("#0369A1"));
    private static readonly IBrush BorderTools = new ImmutableSolidColorBrush(Color.Parse("#B45309"));
    private static readonly IBrush BorderMovement = new ImmutableSolidColorBrush(Color.Parse("#047857"));
    private static readonly IBrush BorderCrafting = new ImmutableSolidColorBrush(Color.Parse("#C2410C"));
    private static readonly IBrush BorderDefault = new ImmutableSolidColorBrush(Color.Parse("#334155"));

    private static readonly IBrush AccentCombat = new ImmutableSolidColorBrush(Color.Parse("#F87171"));
    private static readonly IBrush AccentMagic = new ImmutableSolidColorBrush(Color.Parse("#C084FC"));
    private static readonly IBrush AccentDefense = new ImmutableSolidColorBrush(Color.Parse("#38BDF8"));
    private static readonly IBrush AccentTools = new ImmutableSolidColorBrush(Color.Parse("#FBBF24"));
    private static readonly IBrush AccentMovement = new ImmutableSolidColorBrush(Color.Parse("#34D399"));
    private static readonly IBrush AccentCrafting = new ImmutableSolidColorBrush(Color.Parse("#FB923C"));
    private static readonly IBrush AccentDefault = new ImmutableSolidColorBrush(Color.Parse("#4FB4B8"));

    private static readonly IBrush BarCombat = new ImmutableSolidColorBrush(Color.Parse("#EF4444"));
    private static readonly IBrush BarMagic = new ImmutableSolidColorBrush(Color.Parse("#A855F7"));
    private static readonly IBrush BarDefense = new ImmutableSolidColorBrush(Color.Parse("#0EA5E9"));
    private static readonly IBrush BarTools = new ImmutableSolidColorBrush(Color.Parse("#F59E0B"));
    private static readonly IBrush BarMovement = new ImmutableSolidColorBrush(Color.Parse("#10B981"));
    private static readonly IBrush BarCrafting = new ImmutableSolidColorBrush(Color.Parse("#F97316"));
    private static readonly IBrush BarDefault = new ImmutableSolidColorBrush(Color.Parse("#E5A93C"));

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

    public static (string Rune, IBrush Background, IBrush Border, IBrush Accent) GetCategoryPalette(string category) => category switch
    {
        "Weapons & Combat" => ("⚔️", BgCombat, BorderCombat, AccentCombat),
        "Magic" => ("🔮", BgMagic, BorderMagic, AccentMagic),
        "Defense & Tactics" => ("🛡️", BgDefense, BorderDefense, AccentDefense),
        "Tools & Gathering" => ("⛏️", BgTools, BorderTools, AccentTools),
        "Movement & Survival" => ("🏃", BgMovement, BorderMovement, AccentMovement),
        "Crafting & Homestead" => ("⚒️", BgCrafting, BorderCrafting, AccentCrafting),
        _ => ("ᛟ", BgDefault, BorderDefault, AccentDefault)
    };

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

    public IBrush TileBackground => Category switch
    {
        "Weapons & Combat" => BgCombat,
        "Magic" => BgMagic,
        "Defense & Tactics" => BgDefense,
        "Tools & Gathering" => BgTools,
        "Movement & Survival" => BgMovement,
        "Crafting & Homestead" => BgCrafting,
        _ => BgDefault
    };

    public IBrush TileBorderBrush => Category switch
    {
        "Weapons & Combat" => BorderCombat,
        "Magic" => BorderMagic,
        "Defense & Tactics" => BorderDefense,
        "Tools & Gathering" => BorderTools,
        "Movement & Survival" => BorderMovement,
        "Crafting & Homestead" => BorderCrafting,
        _ => BorderDefault
    };

    public IBrush CategoryAccentColor => Category switch
    {
        "Weapons & Combat" => AccentCombat,
        "Magic" => AccentMagic,
        "Defense & Tactics" => AccentDefense,
        "Tools & Gathering" => AccentTools,
        "Movement & Survival" => AccentMovement,
        "Crafting & Homestead" => AccentCrafting,
        _ => AccentDefault
    };

    public IBrush ProgressBarBrush => Category switch
    {
        "Weapons & Combat" => BarCombat,
        "Magic" => BarMagic,
        "Defense & Tactics" => BarDefense,
        "Tools & Gathering" => BarTools,
        "Movement & Survival" => BarMovement,
        "Crafting & Homestead" => BarCrafting,
        _ => BarDefault
    };
}
