using System.Collections.Generic;
using Avalonia.Media.Imaging;

namespace ValheimCharacterApp.Models;

public sealed class WorldRecord
{
    public long WorldId { get; set; }
    public string WorldName { get; set; } = string.Empty;
    public float PlayTimeHours { get; set; }

    /// <summary>
    /// How this world's name was resolved: "Manual", "LocalFwl", "Auto", "StatsOnly", or "Unlinked".
    /// </summary>
    public string LinkSource { get; set; } = "Unlinked";

    public bool HasManualLink => LinkSource == "Manual";
    public string LinkSourceBadge => LinkSource switch
    {
        "Manual" => "📌 Manual",
        "LocalFwl" => "💾 Local .fwl",
        "Auto" => "🔮 Auto",
        "StatsOnly" => "📊 Stats Only",
        _ => "○ Unlinked"
    };
    public string LinkSourceBg => LinkSource switch
    {
        "Manual" => "#2B2210",
        "LocalFwl" => "#143025",
        "Auto" => "#17253B",
        "StatsOnly" => "#251A30",
        _ => "#1C222D"
    };
    public string LinkSourceFg => LinkSource switch
    {
        "Manual" => "#FBBF24",
        "LocalFwl" => "#34D399",
        "Auto" => "#60A5FA",
        "StatsOnly" => "#C084FC",
        _ => "#94A3B8"
    };
    public int MapVersion => MapData?.Version ?? 0;
    public string MapVersionDisplay => MapData != null ? $"v{MapData.Version}" : "No Map";

    public bool HasCustomSpawn { get; set; }
    public (float X, float Y, float Z) SpawnPoint { get; set; }

    public bool HasLogoutPoint { get; set; }
    public (float X, float Y, float Z) LogoutPoint { get; set; }

    public bool HasDeathPoint { get; set; }
    public (float X, float Y, float Z) DeathPoint { get; set; }

    public (float X, float Y, float Z) HomePoint { get; set; }

    public bool HasMapData { get; set; }
    public int MapDataBytes { get; set; }

    /// <summary>
    /// Raw unparsed or compressed map bytes from the .fch save file.
    /// </summary>
    public byte[]? RawMapBytes { get; set; }

    /// <summary>
    /// Decoded fog-of-war exploration arrays and statistics.
    /// </summary>
    public WorldMapData? MapData { get; set; }

    /// <summary>
    /// Cached rendered exploration bitmap for fast UI rendering.
    /// </summary>
    public WriteableBitmap? CachedMapBitmap { get; set; }
    public bool CachedIncludeOthers { get; set; }

    public List<MapPinRecord> Pins { get; set; } = new();
    public int PinCount => Pins.Count;

    public string PlayTimeDisplay => $"{PlayTimeHours:N1} hrs ({(PlayTimeHours / 24f):N1} days)";
    public string SpawnDisplay => HasCustomSpawn ? $"{SpawnPoint.X:0}, {SpawnPoint.Y:0}, {SpawnPoint.Z:0}" : "Default";
    public string LogoutDisplay => HasLogoutPoint ? $"{LogoutPoint.X:0}, {LogoutPoint.Y:0}, {LogoutPoint.Z:0}" : "None";
    public string DeathDisplay => HasDeathPoint ? $"{DeathPoint.X:0}, {DeathPoint.Y:0}, {DeathPoint.Z:0}" : "None";
    public string HomeDisplay => $"{HomePoint.X:0}, {HomePoint.Y:0}, {HomePoint.Z:0}";

    public string ExplorationDisplay => MapData != null
        ? MapData.ExplorationSummaryDisplay
        : (HasMapData ? $"{MapDataBytes:N0} bytes saved" : "No map data");
}

public sealed class KnownWorldPlaytimeEntry
{
    public string WorldName { get; init; } = string.Empty;
    public float PlayTimeHours { get; init; }
    public long? LinkedWorldId { get; init; }
    public string LinkedSource { get; init; } = string.Empty;
    public System.Windows.Input.ICommand? LinkToSelectedCommand { get; init; }

    public string PlayTimeDisplay => $"{PlayTimeHours:N1} hrs";
    public bool IsLinked => LinkedWorldId.HasValue && LinkedWorldId.Value != 0;
    public string LinkSummary => IsLinked
        ? $"→ UID {LinkedWorldId} ({LinkedSource})"
        : "Not linked to a map record";
    public string LinkSummaryFg => IsLinked ? "#34D399" : "#94A3B8";
}
