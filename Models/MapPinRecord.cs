namespace ValheimCharacterApp.Models;

public sealed class MapPinRecord
{
    public string RawName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int PinType { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string IconRune { get; set; } = string.Empty;
    public (float X, float Y, float Z) Position { get; set; }
    public bool IsChecked { get; set; }
    public long OwnerId { get; set; }
    public string Author { get; set; } = string.Empty;

    public string PositionDisplay => $"X: {Position.X:0}, Y: {Position.Y:0}, Z: {Position.Z:0}";
    public string StatusDisplay => IsChecked ? "✓ Checked (Crossed Out)" : "Active";
}
