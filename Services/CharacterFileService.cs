using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ValheimCharacterApp.Models;

namespace ValheimCharacterApp.Services;

public sealed class CharacterFileService
{
    public record CharacterFileEntry(string Name, string Path, DateTime LastModified, long SizeBytes)
    {
        public string DisplayName => $"{Name} ({LastModified:yyyy-MM-dd HH:mm})";
    }

    public static List<CharacterFileEntry> DiscoverCharacterFiles()
    {
        var found = new List<CharacterFileEntry>();
        var scannedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void ScanDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir) || !scannedPaths.Add(dir)) return;

            try
            {
                foreach (var file in Directory.GetFiles(dir, "*.fch", SearchOption.TopDirectoryOnly))
                {
                    // Avoid auto-backups from cluttering the primary list if main file exists
                    var fi = new FileInfo(file);
                    string charName = Path.GetFileNameWithoutExtension(fi.Name);

                    found.Add(new CharacterFileEntry(charName, fi.FullName, fi.LastWriteTime, fi.Length));
                }
            }
            catch
            {
                // Ignore permission or inaccessible folders
            }
        }

        // 1. Windows LocalLow
        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(userProfile))
        {
            ScanDirectory(Path.Combine(userProfile, "AppData", "LocalLow", "IronGate", "Valheim", "characters"));
            ScanDirectory(Path.Combine(userProfile, "AppData", "LocalLow", "IronGate", "Valheim", "characters_local"));
        }

        // 2. Windows Steam userdata
        string[] steamBases =
        {
            @"C:\Program Files (x86)\Steam\userdata",
            @"C:\Program Files\Steam\userdata",
            @"D:\Steam\userdata",
            @"E:\Steam\userdata"
        };

        foreach (var sBase in steamBases)
        {
            if (Directory.Exists(sBase))
            {
                try
                {
                    foreach (var userDir in Directory.GetDirectories(sBase))
                    {
                        string charDir = Path.Combine(userDir, "892970", "remote", "characters");
                        ScanDirectory(charDir);
                    }
                }
                catch { }
            }
        }

        // 3. Linux Paths
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(home))
        {
            ScanDirectory(Path.Combine(home, ".config", "unity3d", "IronGate", "Valheim", "characters"));
            ScanDirectory(Path.Combine(home, ".config", "unity3d", "IronGate", "Valheim", "characters_local"));

            string[] linuxSteamBases =
            {
                Path.Combine(home, ".steam", "steam", "userdata"),
                Path.Combine(home, ".local", "share", "Steam", "userdata")
            };
            foreach (var ls in linuxSteamBases)
            {
                if (Directory.Exists(ls))
                {
                    try
                    {
                        foreach (var uDir in Directory.GetDirectories(ls))
                        {
                            ScanDirectory(Path.Combine(uDir, "892970", "remote", "characters"));
                        }
                    }
                    catch { }
                }
            }
        }

        // Sort by LastModified descending
        return found
            .GroupBy(f => f.Path, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderByDescending(f => f.LastModified)
            .ToList();
    }

    public static CharacterProfile LoadCharacter(string path)
    {
        return FchParser.Parse(path);
    }
}
