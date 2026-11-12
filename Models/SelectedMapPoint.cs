using System;
using Avalonia.Media;
using ValheimCharacterApp.Services;

namespace ValheimCharacterApp.Models;

public sealed class SelectedMapPoint
{
    public string Kind { get; set; } = "Picked Point"; // "Pin", "Spawn", "Logout", "Death", "Home", "Picked Point"
    public string Title { get; set; } = "Picked Location";
    public string Subtitle { get; set; } = "Custom Coordinate";
    public string IconRune { get; set; } = "📍";
    public (float X, float Y, float Z) WorldPos { get; set; }

    public double NormX { get; set; }
    public double NormY { get; set; }

    public double CanvasX => (NormX * 1000.0) - 14.0;
    public double CanvasY => (NormY * 1000.0) - 14.0;

    public float DistanceToOrigin { get; set; }
    public float? DistanceToSpawn { get; set; }
    public float? DistanceToLogout { get; set; }
    public float? DistanceToDeath { get; set; }
    public float? DistanceToHome { get; set; }

    public MapPinRecord? AssociatedPin { get; set; }
    public ScaleTransform? MarkerScaleTransform { get; set; }

    public string CoordinatesDisplay => $"X: {WorldPos.X:N0}, Y: {WorldPos.Y:N0}, Z: {WorldPos.Z:N0}";
    public string DistanceToOriginDisplay => $"{DistanceToOrigin:N0}m";
    public string DistanceToSpawnDisplay => DistanceToSpawn.HasValue ? $"{DistanceToSpawn.Value:N0}m" : "N/A";
    public string DistanceToLogoutDisplay => DistanceToLogout.HasValue ? $"{DistanceToLogout.Value:N0}m" : "N/A";
    public string DistanceToDeathDisplay => DistanceToDeath.HasValue ? $"{DistanceToDeath.Value:N0}m" : "N/A";
    public string DistanceToHomeDisplay => DistanceToHome.HasValue ? $"{DistanceToHome.Value:N0}m" : "N/A";

    public static SelectedMapPoint FromWorldCoords(float x, float y, float z, WorldRecord? world, string title = "Picked Location")
    {
        var (normX, normY) = WorldMapRenderer.WorldToNormalized(x, z);
        var pt = new SelectedMapPoint
        {
            Kind = "Picked Point",
            Title = title,
            Subtitle = "Selected Coordinate",
            IconRune = "📍",
            WorldPos = (x, y, z),
            NormX = normX,
            NormY = normY,
            DistanceToOrigin = (float)Math.Sqrt(x * x + z * z)
        };

        if (world != null)
        {
            if (world.HasCustomSpawn)
            {
                float dx = x - world.SpawnPoint.X;
                float dz = z - world.SpawnPoint.Z;
                pt.DistanceToSpawn = (float)Math.Sqrt(dx * dx + dz * dz);
            }

            if (world.HasLogoutPoint)
            {
                float dx = x - world.LogoutPoint.X;
                float dz = z - world.LogoutPoint.Z;
                pt.DistanceToLogout = (float)Math.Sqrt(dx * dx + dz * dz);
            }

            if (world.HasDeathPoint)
            {
                float dx = x - world.DeathPoint.X;
                float dz = z - world.DeathPoint.Z;
                pt.DistanceToDeath = (float)Math.Sqrt(dx * dx + dz * dz);
            }

            if (world.HomePoint != (0f, 0f, 0f))
            {
                float dx = x - world.HomePoint.X;
                float dz = z - world.HomePoint.Z;
                pt.DistanceToHome = (float)Math.Sqrt(dx * dx + dz * dz);
            }
        }

        return pt;
    }

    public static SelectedMapPoint FromPin(MapPinRecord pin, WorldRecord? world)
    {
        var pt = FromWorldCoords(pin.Position.X, pin.Position.Y, pin.Position.Z, world, pin.DisplayName);
        pt.Kind = "Pin";
        pt.Subtitle = pin.TypeName;
        pt.IconRune = pin.IconRune;
        pt.AssociatedPin = pin;
        return pt;
    }

    public static SelectedMapPoint FromMarker(WorldMapMarkerItem marker, WorldRecord? world)
    {
        var pt = FromWorldCoords(marker.WorldPos.X, marker.WorldPos.Y, marker.WorldPos.Z, world, marker.Title);
        pt.Kind = marker.Kind;
        pt.Subtitle = marker.Subtitle;
        pt.IconRune = marker.IconRune;
        return pt;
    }
}

