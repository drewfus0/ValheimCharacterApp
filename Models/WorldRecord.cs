using System.Collections.Generic;
using Avalonia.Media.Imaging;

namespace ValheimCharacterApp.Models;

public sealed class WorldRecord
{
    public long WorldId { get; set; }
    public string WorldName { get; set; } = string.Empty;
    public float PlayTimeHours { get; set; }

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
