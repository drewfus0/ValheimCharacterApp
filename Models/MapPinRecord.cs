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

    public bool IsCreatedByMe { get; set; } = true;
    public bool IsShared => !IsCreatedByMe;

    public string CreatorDisplay
    {
        get
        {
            if (IsCreatedByMe) return "You (Local Player)";
            if (!string.IsNullOrWhiteSpace(Author)) return $"Shared by {Author}";
            if (OwnerId != 0) return $"Shared (Player {OwnerId})";
            return "You (Local Player)";
        }
    }

    public string ShareBadgeText => IsCreatedByMe ? "My Marker" : "Shared";
    public string ShareBadgeBg => IsCreatedByMe ? "#143322" : "#2A1938";
    public string ShareBadgeBorder => IsCreatedByMe ? "#22C55E" : "#A855F7";
    public string ShareBadgeFg => IsCreatedByMe ? "#4ADE80" : "#C084FC";

    public float DistanceFromReference { get; set; }
    public string DistanceDisplay => DistanceFromReference >= 1000f
        ? $"{DistanceFromReference / 1000f:N1} km"
        : $"{DistanceFromReference:N0} m";

    public string PositionDisplay => $"X: {Position.X:0}, Y: {Position.Y:0}, Z: {Position.Z:0}";
    public string StatusDisplay => IsChecked ? "✓ Checked (Crossed Out)" : "Active";
}
