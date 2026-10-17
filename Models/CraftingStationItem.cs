namespace ValheimCharacterApp.Models;

public sealed class CraftingStationItem
{
    public string Name { get; set; } = string.Empty;
    public string RawKey { get; set; } = string.Empty;
    public int Level { get; set; } = 1;
    public string IconRune { get; set; } = "⚒️";
    public string Category { get; set; } = "Crafting";

    public string LevelDisplay => Level > 0 ? $"Level {Level}" : "Unlocked";
}
