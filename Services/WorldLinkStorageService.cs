using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ValheimCharacterApp.Services;

/// <summary>
/// Persists manual WorldId (UID) -> WorldName links in %LOCALAPPDATA%\ValheimCharacterApp\world_links.json
/// so remote/dedicated servers without a local .fwl file stay accurately linked across sessions and characters.
/// Never modifies Valheim .fch or .fwl save files.
/// </summary>
public sealed class WorldLinkStorageService
{
    private static readonly Lazy<WorldLinkStorageService> _instance = new(() => new WorldLinkStorageService());
    public static WorldLinkStorageService Instance => _instance.Value;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private Dictionary<long, string>? _cache;

    public string GetStorageFilePath()
    {
        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(localApp))
        {
            localApp = AppContext.BaseDirectory;
        }

        string dir = Path.Combine(localApp, "ValheimCharacterApp");
        if (!Directory.Exists(dir))
        {
            try
            {
                Directory.CreateDirectory(dir);
            }
            catch
            {
                dir = AppContext.BaseDirectory;
            }
        }

        return Path.Combine(dir, "world_links.json");
    }

    public Dictionary<long, string> LoadLinks()
    {
        if (_cache != null)
        {
            return new Dictionary<long, string>(_cache);
        }

        var result = new Dictionary<long, string>();
        string path = GetStorageFilePath();
        if (File.Exists(path))
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(stream, JsonOptions);
                if (raw != null)
                {
                    foreach (var kv in raw)
                    {
                        if (long.TryParse(kv.Key, out long uid) && !string.IsNullOrWhiteSpace(kv.Value))
                        {
                            result[uid] = kv.Value.Trim();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading world_links.json: {ex.Message}");
            }
        }

        _cache = new Dictionary<long, string>(result);
        return result;
    }

    public void SetLink(long worldId, string worldName)
    {
        if (worldId == 0 || string.IsNullOrWhiteSpace(worldName)) return;

        var links = LoadLinks();
        links[worldId] = worldName.Trim();
        SaveLinks(links);
    }

    public bool RemoveLink(long worldId)
    {
        var links = LoadLinks();
        if (!links.Remove(worldId)) return false;
        SaveLinks(links);
        return true;
    }

    private void SaveLinks(Dictionary<long, string> links)
    {
        _cache = new Dictionary<long, string>(links);
        try
        {
            string path = GetStorageFilePath();
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var serializable = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in links)
            {
                serializable[kv.Key.ToString()] = kv.Value;
            }

            string json = JsonSerializer.Serialize(serializable, JsonOptions);
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving world_links.json: {ex.Message}");
        }
    }
}
