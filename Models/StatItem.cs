namespace ValheimCharacterApp.Models;

public sealed class StatItem
{
    public int DifficultyIndex { get; set; }
    public string DifficultyName { get; set; } = "Default";
    public string DifficultySummary { get; set; } = string.Empty;
    public string DifficultyDisplay => !string.IsNullOrEmpty(DifficultySummary) ? DifficultySummary : DifficultyName;
    public string Category { get; set; } = "General";
    public string Name { get; set; } = string.Empty;
    public float RawValue { get; set; }
    public string FormattedValue { get; set; } = string.Empty;

    public string CategoryRune => Category switch
    {
        "Combat" => "⚔️",
        "Mortality" => "💀",
        "Exploration & Travel" => "🧭",
        "Crafting & Building" => "🔨",
        "Gathering & Agriculture" => "🌾",
        _ => "📜"
    };

    public string TileBackground => Category switch
    {
        "Combat" => "#201215",
        "Mortality" => "#1E1224",
        "Exploration & Travel" => "#0F1A26",
        "Crafting & Building" => "#24160F",
        "Gathering & Agriculture" => "#10221A",
        _ => "#181D26"
    };

    public string TileBorderBrush => Category switch
    {
        "Combat" => "#8B2222",
        "Mortality" => "#6B21A8",
        "Exploration & Travel" => "#0369A1",
        "Crafting & Building" => "#C2410C",
        "Gathering & Agriculture" => "#047857",
        _ => "#334155"
    };

    public string CategoryAccentColor => Category switch
    {
        "Combat" => "#F87171",
        "Mortality" => "#E879F9",
        "Exploration & Travel" => "#38BDF8",
        "Crafting & Building" => "#FB923C",
        "Gathering & Agriculture" => "#34D399",
        _ => "#94A3B8"
    };

    public string ValueColor => Category switch
    {
        "Combat" => "#FCA5A5",
        "Mortality" => "#F0ABFC",
        "Exploration & Travel" => "#BAE6FD",
        "Crafting & Building" => "#FED7AA",
        "Gathering & Agriculture" => "#A7F3D0",
        _ => "#F7CA6D"
    };
}
