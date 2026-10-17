namespace ValheimCharacterApp.Models;

public sealed class StatItem
{
    public int DifficultyIndex { get; set; }
    public string DifficultyName { get; set; } = "Normal";
    public string Category { get; set; } = "General";
    public string Name { get; set; } = string.Empty;
    public float RawValue { get; set; }
    public string FormattedValue { get; set; } = string.Empty;
}
