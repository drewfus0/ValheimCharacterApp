using System;

namespace ValheimCharacterApp.Models;

public sealed class WorldMapData
{
    public int Version { get; set; }
    public int TextureSize { get; set; } = 2048;

    /// <summary>
    /// Non-zero represents cells explored directly by this character.
    /// Row-major array: [y * TextureSize + x]
    /// </summary>
    public byte[] Explored { get; set; } = [];

    /// <summary>
    /// Non-zero represents cells explored via shared cartography tables.
    /// Row-major array: [y * TextureSize + x]
    /// </summary>
    public byte[] ExploredOthers { get; set; } = [];

    public int OwnExploredCount { get; set; }
    public int OthersExploredCount { get; set; }
    public int TotalPlayableCells { get; set; }

    public double OwnExploredPercentage => TotalPlayableCells > 0 ? (double)OwnExploredCount / TotalPlayableCells * 100.0 : 0.0;
    public double TotalExploredPercentage => TotalPlayableCells > 0 ? (double)(OwnExploredCount + OthersExploredCount) / TotalPlayableCells * 100.0 : 0.0;

    public bool HasReceivedMapData => OthersExploredCount > 0 || (ExploredOthers != null && ExploredOthers.Length > 0);

    public string ExplorationSummaryDisplay => TotalPlayableCells > 0
        ? $"{OwnExploredPercentage:F1}% Discovered ({OwnExploredCount:N0} tiles)"
        : "No exploration data";

    public string SharedSummaryDisplay => OthersExploredCount > 0 && TotalPlayableCells > 0
        ? $"+{((double)OthersExploredCount / TotalPlayableCells * 100.0):F1}% via Cartography ({OthersExploredCount:N0} tiles)"
        : "No cartography sharing";
}
