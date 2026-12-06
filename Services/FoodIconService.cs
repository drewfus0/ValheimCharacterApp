using System;
using System.Collections.Concurrent;
using System.IO;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ValheimCharacterApp.Services;

/// <summary>
/// Service providing cached official in-game Valheim food &amp; feast icons from embedded Avalonia resources.
/// </summary>
public static class FoodIconService
{
    private static readonly ConcurrentDictionary<string, Bitmap?> IconCache = new(StringComparer.OrdinalIgnoreCase);

    public static Bitmap? GetIcon(string itemToken)
    {
        if (string.IsNullOrWhiteSpace(itemToken))
        {
            return null;
        }

        string key = itemToken.TrimStart('$');
        var bmp = IconCache.GetOrAdd(key, LoadIconBitmap);
        return bmp ?? GameIconService.GetItemIcon(null, null, itemToken);
    }

    public static Bitmap? GetIngredientIcon(string ingredientName)
    {
        if (string.IsNullOrWhiteSpace(ingredientName))
        {
            return null;
        }

        string clean = ingredientName;
        int parenIdx = clean.IndexOf('(');
        if (parenIdx > 0) clean = clean.Substring(0, parenIdx);
        int slashIdx = clean.IndexOf('/');
        if (slashIdx > 0) clean = clean.Substring(0, slashIdx);

        var sb = new System.Text.StringBuilder(clean.Length);
        foreach (char c in clean)
        {
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        }

        string slug = sb.ToString();
        if (slug.Length == 0) return null;

        slug = slug switch
        {
            "eggs" => "egg",
            "sealmeat" => "sealblubber",
            "anglerfish" => "rawfish",
            _ => slug
        };

        var bmp = IconCache.GetOrAdd($"ing_{slug}", LoadIconBitmap);
        return bmp ?? GameIconService.GetItemIcon(null, clean);
    }

    private static Bitmap? LoadIconBitmap(string key)
    {
        try
        {
            var uri = new Uri($"avares://ValheimCharacterApp/Assets/FoodIcons/{key}.png");
            if (AssetLoader.Exists(uri))
            {
                using var stream = AssetLoader.Open(uri);
                return new Bitmap(stream);
            }

            string[] candidatePaths =
            {
                Path.Combine(AppContext.BaseDirectory, "Assets", "FoodIcons", $"{key}.png"),
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Assets", "FoodIcons", $"{key}.png"),
                $@"c:\Users\drewf\vscode\ValheimCharacterApp\Assets\FoodIcons\{key}.png"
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
            // Fall back gracefully to FocusRune
        }

        return null;
    }
}
