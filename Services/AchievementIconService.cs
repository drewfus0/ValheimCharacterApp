using System;
using System.Collections.Concurrent;
using System.IO;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ValheimCharacterApp.Services;

/// <summary>
/// Service providing cached official in-game achievement icons from embedded Avalonia resources.
/// </summary>
public static class AchievementIconService
{
    private static readonly ConcurrentDictionary<string, Bitmap?> IconCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Retrieves a cached Bitmap for the given achievement identifier, or null if unavailable.
    /// </summary>
    public static Bitmap? GetIcon(string achievementId)
    {
        if (string.IsNullOrWhiteSpace(achievementId))
        {
            return null;
        }

        return IconCache.GetOrAdd(achievementId, LoadIconBitmap);
    }

    private static Bitmap? LoadIconBitmap(string id)
    {
        try
        {
            // 1. Try loading from embedded Avalonia resource stream
            var uri = new Uri($"avares://ValheimCharacterApp/Assets/Achievements/{id}.jpg");
            if (AssetLoader.Exists(uri))
            {
                using var stream = AssetLoader.Open(uri);
                return new Bitmap(stream);
            }

            // 2. Fallback candidate paths on filesystem (useful for test runners or loose asset folders)
            string[] candidatePaths =
            {
                Path.Combine(AppContext.BaseDirectory, "Assets", "Achievements", $"{id}.jpg"),
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Assets", "Achievements", $"{id}.jpg"),
                $@"c:\Users\drewf\vscode\ValheimCharacterApp\Assets\Achievements\{id}.jpg"
            };

            foreach (var path in candidatePaths)
            {
                if (File.Exists(path))
                {
                    using var stream = File.OpenRead(path);
                    return new Bitmap(stream);
                }
            }
        }
        catch
        {
            // Fall back gracefully to null so the UI uses CardIcon rune/symbol
        }

        return null;
    }
}
