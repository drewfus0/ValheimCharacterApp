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
                Path.Combine(home, ".steam", "debian-installation", "userdata"),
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

    public static Dictionary<long, string> DiscoverWorlds()
    {
        var map = new Dictionary<long, string>();
        var scannedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void ScanWorldsDir(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir) || !scannedDirs.Add(dir)) return;

            try
            {
                foreach (var file in Directory.GetFiles(dir, "*.fwl", SearchOption.AllDirectories))
                {
                    try
                    {
                        byte[] data;
                        using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            data = new byte[fs.Length];
                            fs.ReadExactly(data, 0, data.Length);
                        }
                        if (data.Length < 8) continue;
                        int len = BitConverter.ToInt32(data, 0);
                        if (len <= 0 || len > data.Length - 4) continue;
                        byte[] payload = new byte[len];
                        Buffer.BlockCopy(data, 4, payload, 0, len);

                        using var pkg = new ZPackage(payload);
                        pkg.ReadInt(); // version
                        string name = pkg.ReadString();
                        pkg.ReadString(); // seedName
                        pkg.ReadInt(); // seed
                        long uid = pkg.ReadLong();

                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            map[uid] = name;
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(userProfile))
        {
            ScanWorldsDir(Path.Combine(userProfile, "AppData", "LocalLow", "IronGate", "Valheim", "worlds"));
            ScanWorldsDir(Path.Combine(userProfile, "AppData", "LocalLow", "IronGate", "Valheim", "worlds_local"));
            ScanWorldsDir(Path.Combine(userProfile, ".config", "unity3d", "IronGate", "Valheim", "worlds"));
            ScanWorldsDir(Path.Combine(userProfile, ".config", "unity3d", "IronGate", "Valheim", "worlds_local"));
        }

        string[] steamBases =
        {
            @"C:\Program Files (x86)\Steam\userdata",
            @"C:\Program Files\Steam\userdata",
            @"D:\Steam\userdata",
            @"E:\Steam\userdata",
            Path.Combine(userProfile, ".steam", "steam", "userdata"),
            Path.Combine(userProfile, ".steam", "debian-installation", "userdata"),
            Path.Combine(userProfile, ".local", "share", "Steam", "userdata")
        };

        foreach (var sBase in steamBases)
        {
            if (Directory.Exists(sBase))
            {
                try
                {
                    foreach (var userDir in Directory.GetDirectories(sBase))
                    {
                        ScanWorldsDir(Path.Combine(userDir, "892970", "remote", "worlds"));
                    }
                }
                catch { }
            }
        }

        return map;
    }

    public static CharacterProfile LoadCharacter(string path)
    {
        return FchParser.Parse(path);
    }
}
