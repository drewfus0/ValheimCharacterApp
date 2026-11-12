using System.Windows.Input;
using Avalonia.Media;
using ValheimCharacterApp.Services;

namespace ValheimCharacterApp.Models;

public sealed class WorldMapMarkerItem
{
    public string Kind { get; set; } = string.Empty; // "Spawn", "Logout", "Death", "Home", "Pin"
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string IconRune { get; set; } = string.Empty;
    public (float X, float Y, float Z) WorldPos { get; set; }

    public double NormX { get; set; }
    public double NormY { get; set; }

    /// <summary>
    /// X coordinate on the normalized 1000x1000 map canvas, centered for a 20px marker.
    /// </summary>
    public double CanvasX => (NormX * 1000.0) - 10.0;

    /// <summary>
    /// Y coordinate on the normalized 1000x1000 map canvas, centered for a 20px marker.
    /// </summary>
    public double CanvasY => (NormY * 1000.0) - 10.0;

    public string BadgeBg { get; set; } = "#263346";
    public string BadgeBorder { get; set; } = "#38BDF8";
    public string IconColor { get; set; } = "#F8FAFC";

    public bool IsKeyPoint { get; set; }
    public bool IsPin { get; set; }
    public MapPinRecord? AssociatedPin { get; set; }
    public ICommand? SelectCommand { get; set; }
    public ScaleTransform? MarkerScaleTransform { get; set; }

    public string TooltipText => $"{IconRune} {Title}\nType: {Subtitle}\nCoordinates: {WorldPos.X:0}, {WorldPos.Y:0}, {WorldPos.Z:0}";

    public static WorldMapMarkerItem CreateKeyPoint(string kind, string title, string rune, (float X, float Y, float Z) pos, string bg, string border, string iconColor)
    {
        var (nx, ny) = WorldMapRenderer.WorldToNormalized(pos.X, pos.Z);
        return new WorldMapMarkerItem
        {
            Kind = kind,
            Title = title,
            Subtitle = $"{kind} Position",
            IconRune = rune,
            WorldPos = pos,
            NormX = nx,
            NormY = ny,
            BadgeBg = bg,
            BadgeBorder = border,
            IconColor = iconColor,
            IsKeyPoint = true
        };
    }

    public static WorldMapMarkerItem FromPin(MapPinRecord pin)
    {
        var (nx, ny) = WorldMapRenderer.WorldToNormalized(pin.Position.X, pin.Position.Z);
        return new WorldMapMarkerItem
        {
            Kind = "Pin",
            Title = pin.DisplayName,
            Subtitle = pin.TypeName,
            IconRune = pin.IconRune,
            WorldPos = pin.Position,
            NormX = nx,
            NormY = ny,
            BadgeBg = pin.IsCreatedByMe ? "#1E2A3A" : "#1A262F",
            BadgeBorder = pin.IsCreatedByMe ? "#D4A24E" : "#38BDF8",
            IconColor = pin.IsCreatedByMe ? "#FDE047" : "#7DD3FC",
            IsPin = true,
            AssociatedPin = pin
        };
    }
}
