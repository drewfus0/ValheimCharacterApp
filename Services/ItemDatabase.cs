using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia.Platform;
using ValheimCharacterApp.Models;

namespace ValheimCharacterApp.Services;

public sealed partial class ItemDatabase
{
    [GeneratedRegex("<.*?>")]
    private static partial Regex MarkupTagRegex();
    private static readonly Lazy<ItemDatabase> _instance = new(() => new ItemDatabase());
    public static ItemDatabase Instance => _instance.Value;

    private readonly Dictionary<int, ItemEntry> _itemsByHash = new();
    private readonly Dictionary<string, ItemEntry> _itemsByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _localization = new(StringComparer.OrdinalIgnoreCase);

    public record ItemEntry(string Prefab, string Name, string Desc, string Category);

    public ItemDatabase()
    {
        LoadLocalization();
        LoadItems();
    }

    private void LoadLocalization()
    {
        try
        {
            Stream? stream = null;
            try
            {
                var uri = new Uri("avares://ValheimCharacterApp/Assets/localization_en.json");
                if (AssetLoader.Exists(uri))
                {
                    stream = AssetLoader.Open(uri);
                }
            }
            catch
            {
                // AssetLoader not initialized in unit tests / console mode
            }

            if (stream == null)
            {
                string[] candidates =
                {
                    Path.Combine(AppContext.BaseDirectory, "Assets", "localization_en.json"),
                    Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Assets", "localization_en.json"),
                    @"c:\Users\drewf\vscode\ValheimCharacterApp\Assets\localization_en.json"
                };
                foreach (var c in candidates)
                {
                    if (File.Exists(c))
                    {
                        stream = File.OpenRead(c);
                        break;
                    }
                }
            }

            if (stream != null)
            {
                using (stream)
                using (var doc = JsonDocument.Parse(stream))
                {
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        _localization[prop.Name] = StripMarkupTags(prop.Value.GetString() ?? string.Empty);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading localization: {ex.Message}");
        }
    }


    private void LoadItems()
    {
        try
        {
            Stream? stream = null;
            try
            {
                var uri = new Uri("avares://ValheimCharacterApp/Assets/items.json");
                if (AssetLoader.Exists(uri))
                {
                    stream = AssetLoader.Open(uri);
                }
            }
            catch
            {
                // AssetLoader not initialized in unit tests / console mode
            }

            if (stream == null)
            {
                string[] candidates =
                {
                    Path.Combine(AppContext.BaseDirectory, "Assets", "items.json"),
                    Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Assets", "items.json"),
                    @"c:\Users\drewf\vscode\ValheimCharacterApp\Assets\items.json"
                };
                foreach (var c in candidates)
                {
                    if (File.Exists(c))
                    {
                        stream = File.OpenRead(c);
                        break;
                    }
                }
            }

            if (stream != null)
            {
                using (stream)
                using (var doc = JsonDocument.Parse(stream))
                {
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        if (int.TryParse(prop.Name, out int hash))
                        {
                            var obj = prop.Value;
                            string prefab = obj.GetProperty("prefab").GetString() ?? "";
                            string name = obj.GetProperty("name").GetString() ?? prefab;
                            string desc = obj.GetProperty("desc").GetString() ?? "";
                            string cat = obj.GetProperty("category").GetString() ?? "Misc";

                            var entry = new ItemEntry(prefab, name, desc, cat);
                            _itemsByHash[hash] = entry;
                            if (!string.IsNullOrEmpty(prefab))
                            {
                                _itemsByName[prefab] = entry;
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading items: {ex.Message}");
        }
    }


    public string Localize(string key, string fallback = "")
    {
        if (string.IsNullOrEmpty(key)) return fallback;
        string clean = key.AsSpan().Trim().TrimStart('$').ToString();
        if (_localization.TryGetValue(clean, out var val) && !string.IsNullOrWhiteSpace(val))
        {
            return val;
        }
        return string.IsNullOrEmpty(fallback) ? StripMarkupTags(key) : StripMarkupTags(fallback);
    }

    public static string StripMarkupTags(string text)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains('<')) return text;
        return MarkupTagRegex().Replace(text, string.Empty).Trim();
    }

    public ItemEntry GetItemByHash(int hash)
    {
        if (_itemsByHash.TryGetValue(hash, out var entry)) return entry;
        return new ItemEntry($"Item_{hash}", $"Unknown ({hash})", string.Empty, "Misc");
    }

    public ItemEntry GetItemByPrefab(string prefab)
    {
        if (string.IsNullOrEmpty(prefab)) return new ItemEntry("", "None", "", "Misc");
        if (_itemsByName.TryGetValue(prefab, out var entry)) return entry;
        int h = ValheimHash.GetStableHashCode(prefab);
        if (_itemsByHash.TryGetValue(h, out entry)) return entry;
        string locName = Localize(prefab, prefab);
        return new ItemEntry(prefab, locName, string.Empty, "Misc");
    }
}
