using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace ValheimCharacterApp.Models;

public sealed class AchievementCategorySummary
{
    public string Category { get; set; } = string.Empty;
    public int Completed { get; set; }
    public int Total { get; set; }
    public IBrush AccentColor { get; set; } = Brushes.Goldenrod;

    public int Percent => Total > 0 ? (int)System.Math.Round(Completed * 100.0 / Total) : 0;
    public string CountDisplay => $"{Completed} / {Total}";
}

public sealed class CompendiumTrophyItem
{
    public string Name { get; set; } = string.Empty;
    public string Biome { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public bool IsCollected { get; set; }

    public Bitmap? IconBitmap => Services.GameIconService.GetItemIcon(null, Name, Token);
    public bool HasIcon => IconBitmap != null;

    public string StatusIcon => IsCollected ? "✓" : "✗";
    public string BadgeBackground => IsCollected ? "#143825" : "#1B2230";
    public string BadgeBorder => IsCollected ? "#22C55E" : "#334155";
    public string TextForeground => IsCollected ? "#E2E8F0" : "#64748B";
    public string IconForeground => IsCollected ? "#4ADE80" : "#EF4444";
    public double ItemOpacity => IsCollected ? 1.0 : 0.7;
}

public sealed class CompendiumBiomeItem
{
    public string Name { get; set; } = string.Empty;
    public bool IsVisited { get; set; }

    public string StatusIcon => IsVisited ? "✓" : "○";
    public string BadgeBackground => IsVisited ? "#143825" : "#18202C";
    public string BadgeBorder => IsVisited ? "#10B981" : "#334155";
    public string TextForeground => IsVisited ? "#34D399" : "#64748B";
}

public sealed class CompendiumEntryItem
{
    public string Name { get; set; } = string.Empty;
    public string RawKey { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty; // "Material", "Recipe", "Milestone"
    public string BadgeBackground => Kind switch
    {
        "Material" => "#1A2B26",
        "Recipe" => "#1B263B",
        _ => "#2B2238"
    };
    public string BadgeForeground => Kind switch
    {
        "Material" => "#34D399",
        "Recipe" => "#38BDF8",
        _ => "#C084FC"
    };
}
