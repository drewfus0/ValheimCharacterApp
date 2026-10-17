namespace ValheimCharacterApp.Models;

public sealed class LoreTextItem
{
    public string Title { get; set; } = string.Empty;
    public string RawKey { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = "Runestone";
    public string IconRune { get; set; } = "ᚱ";

    public bool HasContent => !string.IsNullOrWhiteSpace(Content);
}
