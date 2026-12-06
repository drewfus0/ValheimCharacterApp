using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ValheimCharacterApp.Services;

/// <summary>
/// Unified cached loader for all 1,400+ official Valheim in-game item, trophy, resource,
/// food, and build-piece icons extracted from Valheim's IconAtlas.
/// </summary>
public static class GameIconService
{
    private static readonly Lazy<HashSet<string>> AvailableSlugs = new(LoadIndex);
    private static readonly ConcurrentDictionary<string, Bitmap?> BitmapCache = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["boarmeat"] = "rawmeat",
        ["meatraw"] = "rawmeat",
        ["boarmeatcooked"] = "meatcooked",
        ["deermeatcooked"] = "deermeatcooked",
        ["bjornmeatcooked"] = "bjornmeat",
        ["bearmeat"] = "bjornmeatuncooked",
        ["feastoceans"] = "feastocean",
        ["magicallystuffedmushroom"] = "stuffedmagicshroom",
        ["magicallystuffedshroom"] = "stuffedmagicshroom",
        ["smokedmoosemeat"] = "smokedmoose",
        ["bonemawmeatcooked"] = "bonemawserpentmeatcooked",
        ["blubbercooked"] = "sealblubbercooked",
        ["wolfskewer"] = "wolfmeatskewer",
        ["raspberries"] = "raspberry",
        ["cloudberries"] = "cloudberry",
        ["vineberrycluster"] = "vineberry",
        ["jotunpuffs"] = "mushroomjotunpuffs",
        ["magecap"] = "mushroommagecap",
        ["smokepuff"] = "mushroomsmokepuff",
        ["egg"] = "chickenegg",
        ["eggs"] = "chickenegg",
        ["oats"] = "oat",
        ["herbs"] = "spicemountains",
        ["spice"] = "spiceoceans",
        ["seekermeat"] = "bugmeat",
        ["asksvintail"] = "asksvinmeat",
        ["woodroof26"] = "woodroof",
        ["pieceworkbench"] = "workbench",
        ["pieceforge"] = "forge",
        ["meadhealthminor"] = "potionhealthminor",
        ["meadhealthmedium"] = "potionhealthmedium",
        ["meadhealthmajor"] = "potionhealthmajor",
        ["meadhealthlingering"] = "potionhealthlingering",
        ["meadstaminaminor"] = "potionstaminaminor",
        ["meadstaminamedium"] = "potionstaminamedium",
        ["meadstaminalingering"] = "potionstaminalingering",
        ["meadeitrminor"] = "potioneitrminor",
        ["meadeitrlingering"] = "potioneitrlingering",
        ["meadpoisonresist"] = "potionpoisonresist",
        ["meadfrostresist"] = "potionfrostresist",
        ["meadtasty"] = "potiontasty",
        ["meadhasty"] = "potionhasty",
        ["meadstrength"] = "potionstrength",
        ["meadswimmer"] = "potionswimmer",
        ["meadtamer"] = "potiontamer",
        ["meadbzerker"] = "potionbzerker",
        ["meadbugrepellent"] = "potionbugrepellent",
        ["meadlightfoot"] = "potionlightfoot",
        ["meadtrollpheromones"] = "potionpheromones",
        ["lovepotion"] = "potionpheromones",
        ["fireresistancebarleywine"] = "barleywine",
        ["feathers"] = "feathers",
        ["bonefragments"] = "bonefragments",
        ["fragrantbundle"] = "spiceforests",
        ["pungentpebbles"] = "spiceswamps",
        ["upgrader0weapon"] = "upgrader0",
        ["upgrader1weapon"] = "upgrader1",
        ["upgrader2weapon"] = "upgrader2",
        ["upgrader3weapon"] = "upgrader3",
        ["upgrader4weapon"] = "upgrader4",
        ["upgrader5weapon"] = "upgrader5",
        ["upgrader6weapon"] = "upgrader6",
        ["upgrader7weapon"] = "upgrader7",
        ["upgrader0armor"] = "upgrader0a",
        ["upgrader1armor"] = "upgrader1a",
        ["upgrader2armor"] = "upgrader2a",
        ["upgrader3armor"] = "upgrader3a",
        ["upgrader4armor"] = "upgrader4a",
        ["upgrader5armor"] = "upgrader5a",
        ["upgrader6armor"] = "upgrader6a",
        ["upgrader7armor"] = "upgrader7a",
    };

    public static Bitmap? GetItemIcon(string? prefabName, string? displayName = null, string? token = null)
    {
        return ResolveIcon(prefabName, token, displayName);
    }

    public static Bitmap? GetPieceIcon(string? pieceId, string? token = null, string? pieceName = null)
    {
        return ResolveIcon(pieceId, token, pieceName);
    }

    private static Bitmap? ResolveIcon(params string?[] candidates)
    {
        var slugs = AvailableSlugs.Value;
        if (slugs.Count == 0) return null;

        foreach (var raw in candidates)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;

            foreach (var variant in ExpandCandidates(raw))
            {
                if (slugs.Contains(variant))
                {
                    return BitmapCache.GetOrAdd(variant, LoadBitmap);
                }
                if (Aliases.TryGetValue(variant, out var alias) && slugs.Contains(alias))
                {
                    return BitmapCache.GetOrAdd(alias, LoadBitmap);
                }
            }
        }

        return null;
    }

    private static IEnumerable<string> ExpandCandidates(string raw)
    {
        string trimmed = raw.Trim();
        int paren = trimmed.IndexOf('(');
        if (paren > 0) trimmed = trimmed.Substring(0, paren).Trim();

        string s1 = Normalize(trimmed);
        if (s1.Length > 0) yield return s1;

        if (trimmed.StartsWith("$item_", StringComparison.OrdinalIgnoreCase))
        {
            string s2 = Normalize(trimmed.Substring(6));
            if (s2.Length > 0 && s2 != s1) yield return s2;
        }
        else if (trimmed.StartsWith("$piece_", StringComparison.OrdinalIgnoreCase))
        {
            string s2 = Normalize(trimmed.Substring(7));
            if (s2.Length > 0 && s2 != s1) yield return s2;
        }
        else if (trimmed.StartsWith("piece_", StringComparison.OrdinalIgnoreCase))
        {
            string s2 = Normalize(trimmed.Substring(6));
            if (s2.Length > 0 && s2 != s1) yield return s2;
        }
        else if (trimmed.StartsWith("Trophy", StringComparison.OrdinalIgnoreCase))
        {
            // Also try without prefix or with trophy prefix normalized
            string s2 = "trophy" + Normalize(trimmed.Substring(6));
            if (s2 != s1) yield return s2;
        }

        // Some Valheim armor/weapon icons omit "Material" or add/remove trailing numbers
        if (trimmed.EndsWith("_Material", StringComparison.OrdinalIgnoreCase))
        {
            string s3 = Normalize(trimmed.Substring(0, trimmed.Length - 9));
            if (s3.Length > 0 && s3 != s1) yield return s3;
        }
    }

    private static string Normalize(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char c in s)
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }
        return sb.ToString();
    }

    private static HashSet<string> LoadIndex()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            Stream? stream = null;
            var uri = new Uri("avares://ValheimCharacterApp/Assets/game_icons_index.json");
            if (AssetLoader.Exists(uri))
            {
                stream = AssetLoader.Open(uri);
            }
            else
            {
                string[] paths =
                {
                    Path.Combine(AppContext.BaseDirectory, "Assets", "game_icons_index.json"),
                    Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Assets", "game_icons_index.json"),
                    @"c:\Users\drewf\vscode\ValheimCharacterApp\Assets\game_icons_index.json"
                };
                foreach (var p in paths)
                {
                    if (File.Exists(p)) { stream = File.OpenRead(p); break; }
                }
            }

            if (stream != null)
            {
                using (stream)
                using (var doc = JsonDocument.Parse(stream))
                {
                    foreach (var el in doc.RootElement.EnumerateArray())
                    {
                        string? slug = el.GetString();
                        if (!string.IsNullOrEmpty(slug)) set.Add(slug);
                    }
                }
            }
        }
        catch
        {
            // Graceful fallback
        }
        return set;
    }

    private static Bitmap? LoadBitmap(string slug)
    {
        try
        {
            var uri = new Uri($"avares://ValheimCharacterApp/Assets/GameIcons/{slug}.png");
            if (AssetLoader.Exists(uri))
            {
                using var stream = AssetLoader.Open(uri);
                return new Bitmap(stream);
            }

            string[] paths =
            {
                Path.Combine(AppContext.BaseDirectory, "Assets", "GameIcons", $"{slug}.png"),
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Assets", "GameIcons", $"{slug}.png"),
                $@"c:\Users\drewf\vscode\ValheimCharacterApp\Assets\GameIcons\{slug}.png"
            };
            foreach (var p in paths)
            {
                if (File.Exists(p))
                {
                    using var stream = File.OpenRead(p);
                    return new Bitmap(stream);
                }
            }
        }
        catch
        {
            // Graceful fallback
        }
        return null;
    }
}
