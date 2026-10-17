using System;
using System.Collections.Generic;
using System.Linq;
using ValheimCharacterApp.Models;

namespace ValheimCharacterApp.Services;

public static class AchievementEvaluator
{
    private record AchRule(
        string Id,
        string Title,
        string Description,
        string Category,
        float Target,
        bool IsHidden,
        Func<CharacterProfile, (float Progress, List<AchievementPartItem> Parts)> Evaluate
    );

    private record MiniBossCheck(
        string Id,
        string DisplayName,
        string[] EnemyKeys,
        string[] Trophies,
        string[] WorldKeys,
        string[] StatNames
    );

    private static readonly MiniBossCheck[] MiniBosses = new MiniBossCheck[]
    {
        new(
            "Brenna",
            "Brenna (Skeleton)",
            new[] { "skeletonfire", "$enemy_skeletonfire", "Skeleton_Hildir", "skeleton_hildir" },
            new[] { "TrophySkeletonHildir", "$item_trophy_skeleton_hildir", "item_trophy_skeleton_hildir" },
            new[] { "bosshildir1", "hildir1", "BossHildir1", "defeated_brenna" },
            new[] { "Brenna", "skeletonfire" }
        ),
        new(
            "Geirrhafa",
            "Geirrhafa (Fenring Cultist)",
            new[] { "fenringcultist_hildir", "$enemy_fenringcultist_hildir", "cultist_hildir", "$enemy_cultist_hildir", "Fenring_Cultist_Hildir", "fenring_cultist_hildir" },
            new[] { "TrophyCultist_Hildir", "$item_trophy_cultist_hildir", "item_trophy_cultist_hildir" },
            new[] { "bosshildir2", "hildir2", "BossHildir2", "defeated_geirrhafa" },
            new[] { "Geirrhafa", "fenringcultist_hildir" }
        ),
        new(
            "Zil",
            "Zil & Thungr (Fuling duo)",
            new[] { "goblinbrute_hildircombined", "$enemy_goblinbrute_hildircombined", "goblin_hildir", "$enemy_goblin_hildir", "GoblinBrute_HildirCombined" },
            new[] { "TrophyGoblinBruteBrosBrute", "TrophyGoblinBruteBrosShaman", "TrophyGoblinBrute_Hildir", "$item_trophy_goblinbrute_hildir" },
            new[] { "bosshildir3", "hildir3", "BossHildir3", "defeated_zil" },
            new[] { "Zil", "Thungr", "goblinbrute_hildircombined" }
        )
    };

    private static bool CheckMiniBoss(CharacterProfile profile, MiniBossCheck mini)
    {
        // 1. Direct EnemyKillsByType check
        foreach (var k in mini.EnemyKeys)
        {
            if (profile.EnemyKillsByType.TryGetValue(k, out float kills) && kills > 0) return true;
        }
        foreach (var kvp in profile.EnemyKillsByType)
        {
            if (kvp.Value > 0)
            {
                string clean = kvp.Key.Replace("$enemy_", "").Replace("$", "").ToLowerInvariant();
                if (mini.EnemyKeys.Any(k => clean.Contains(k.Replace("$enemy_", "").Replace("$", "").ToLowerInvariant())))
                {
                    return true;
                }
            }
        }

        // 2. Trophies in compendium
        foreach (var tr in mini.Trophies)
        {
            if (profile.Compendium.Trophies.Any(t => t.Equals(tr, StringComparison.OrdinalIgnoreCase) || t.Contains(tr, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        // 3. KnownWorldKeys
        foreach (var wk in mini.WorldKeys)
        {
            if (profile.KnownWorldKeys.TryGetValue(wk, out float val) && val > 0) return true;
            if (profile.KnownWorldKeys.Keys.Any(k => k.Equals(wk, StringComparison.OrdinalIgnoreCase) || k.Contains(wk, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        // 4. Stats matching name or keywords (with markup tags stripped)
        foreach (var s in profile.Stats)
        {
            if (s.RawValue > 0)
            {
                string cleanName = System.Text.RegularExpressions.Regex.Replace(s.Name, "<.*?>", string.Empty).Trim();
                if (mini.StatNames.Any(sn => cleanName.Contains(sn, StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static readonly List<AchRule> Rules = new()
    {
        // ==================== BOSSES & BIOMES ====================
        new("ach_boss1eikthyr", "Eikthyr", "Defeat the Lightning Stag.", "Bosses & Biomes", 1f, true, p =>
        {
            float ok = CheckBoss(p, "eikthyr");
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Eikthyr", DisplayText = ok > 0 ? "Eikthyr Slain" : "Summon with Deer Trophies at Mystical Altar", Current = ok > 0 ? 1 : 0, Target = 1, IsComplete = ok > 0 }
            };
            return (ok > 0 ? 1f : 0f, parts);
        }),

        new("ach_boss2elder", "The Elder", "Defeat the Living Forest.", "Bosses & Biomes", 1f, true, p =>
        {
            float ok = CheckBoss(p, "elder");
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "The Elder", DisplayText = ok > 0 ? "The Elder Slain" : "Burn 3 Ancient Seeds at Black Forest Altar", Current = ok > 0 ? 1 : 0, Target = 1, IsComplete = ok > 0 }
            };
            return (ok > 0 ? 1f : 0f, parts);
        }),

        new("ach_boss3bonemass", "Bonemass", "Defeat the Writhing Dead.", "Bosses & Biomes", 1f, true, p =>
        {
            float ok = CheckBoss(p, "bonemass");
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Bonemass", DisplayText = ok > 0 ? "Bonemass Slain" : "Offer 10 Withered Bones at Swamp Altar", Current = ok > 0 ? 1 : 0, Target = 1, IsComplete = ok > 0 }
            };
            return (ok > 0 ? 1f : 0f, parts);
        }),

        new("ach_boss4moder", "Moder", "Defeat the Dragon Mother.", "Bosses & Biomes", 1f, true, p =>
        {
            float ok = CheckBoss(p, "moder");
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Moder", DisplayText = ok > 0 ? "Moder Slain" : "Offer 3 Dragon Eggs on Mountain Peak", Current = ok > 0 ? 1 : 0, Target = 1, IsComplete = ok > 0 }
            };
            return (ok > 0 ? 1f : 0f, parts);
        }),

        new("ach_boss5yagluth", "Yagluth", "Defeat the Twisted Soul.", "Bosses & Biomes", 1f, true, p =>
        {
            float ok = CheckBoss(p, "yagluth");
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Yagluth", DisplayText = ok > 0 ? "Yagluth Slain" : "Offer 5 Fuling Totems on Plains Altar", Current = ok > 0 ? 1 : 0, Target = 1, IsComplete = ok > 0 }
            };
            return (ok > 0 ? 1f : 0f, parts);
        }),

        new("ach_boss6queen", "The Seeker Queen", "Defeat the Crawling Matriarch.", "Bosses & Biomes", 1f, true, p =>
        {
            float ok = CheckBoss(p, "queen");
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "The Queen", DisplayText = ok > 0 ? "The Seeker Queen Slain" : "Forge Sealbreaker to breach Infested Citadel", Current = ok > 0 ? 1 : 0, Target = 1, IsComplete = ok > 0 }
            };
            return (ok > 0 ? 1f : 0f, parts);
        }),

        new("ach_boss7fader", "Fader", "Defeat the Emerald Flame.", "Bosses & Biomes", 1f, true, p =>
        {
            float ok = CheckBoss(p, "fader");
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Fader", DisplayText = ok > 0 ? "Fader Slain" : "Offer 3 Bell Fragments in Ashlands Altar", Current = ok > 0 ? 1 : 0, Target = 1, IsComplete = ok > 0 }
            };
            return (ok > 0 ? 1f : 0f, parts);
        }),

        new("ach_boss8frozenking", "Kall Fimbulbringer", "Defeat the Shackled One.", "Bosses & Biomes", 1f, true, p =>
        {
            float ok = CheckBoss(p, "frozenking");
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Kall Fimbulbringer", DisplayText = ok > 0 ? "Kall Fimbulbringer Slain" : "Sacrifice 3 Malicious Blood at Aesir Passage", Current = ok > 0 ? 1 : 0, Target = 1, IsComplete = ok > 0 }
            };
            return (ok > 0 ? 1f : 0f, parts);
        }),

        new("ach_allbosses", "The Viking", "Defeat all bosses on any difficulty.", "Bosses & Biomes", 7f, false, p =>
        {
            var bosses = new[] { "eikthyr", "elder", "bonemass", "moder", "yagluth", "queen", "fader" };
            var parts = new List<AchievementPartItem>();
            foreach (var b in bosses)
            {
                bool ok = CheckBoss(p, b) > 0;
                string name = char.ToUpper(b[0]) + b[1..];
                parts.Add(new() { Name = name, DisplayText = ok ? $"{name} (Slain)" : $"{name} (Alive)", Current = ok ? 1 : 0, Target = 1, IsComplete = ok });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        new("ach_allbossesnormal", "The Tough Viking", "Defeat all bosses on normal difficulty or higher.", "Bosses & Biomes", 7f, false, p =>
        {
            var bosses = new[] { "eikthyr", "elder", "bonemass", "moder", "yagluth", "queen", "fader" };
            var parts = new List<AchievementPartItem>();
            foreach (var b in bosses)
            {
                bool ok = CheckBoss(p, b) > 0;
                string name = char.ToUpper(b[0]) + b[1..];
                parts.Add(new() { Name = name, DisplayText = ok ? $"{name} (Normal+ Slain)" : $"{name} (Pending)", Current = ok ? 1 : 0, Target = 1, IsComplete = ok });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        new("ach_allbosseshard", "The Toughest Viking", "Defeat all bosses on hard difficulty.", "Bosses & Biomes", 7f, false, p =>
        {
            var bosses = new[] { "eikthyr", "elder", "bonemass", "moder", "yagluth", "queen", "fader" };
            var parts = new List<AchievementPartItem>();
            foreach (var b in bosses)
            {
                bool ok = CheckBossDifficulty(p, b, 7);
                string name = char.ToUpper(b[0]) + b[1..];
                parts.Add(new() { Name = name, DisplayText = ok ? $"{name} (Hard Slain)" : $"{name} (Hard Pending)", Current = ok ? 1 : 0, Target = 1, IsComplete = ok });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        new("ach_allbossesunarmed", "The Pugilist", "Defeat all bosses using only your fists.", "Bosses & Biomes", 7f, false, p =>
        {
            var bosses = new[] { "eikthyr", "elder", "bonemass", "moder", "yagluth", "queen", "fader" };
            var parts = new List<AchievementPartItem>();
            foreach (var b in bosses)
            {
                string name = char.ToUpper(b[0]) + b[1..];
                parts.Add(new() { Name = name, DisplayText = $"{name} (Unarmed Challenge)", Current = 0, Target = 1, IsComplete = false });
            }
            return (0f, parts);
        }),

        new("ach_allminibosses", "Odin is Pleased", "Defeat all minibosses.", "Bosses & Biomes", 3f, false, p =>
        {
            var parts = new List<AchievementPartItem>();
            foreach (var mini in MiniBosses)
            {
                if (mini == null) continue;
                bool ok = CheckMiniBoss(p, mini);
                parts.Add(new()
                {
                    Name = mini.DisplayName,
                    DisplayText = ok ? $"{mini.DisplayName} Slain" : $"{mini.DisplayName} Undefeated",
                    Current = ok ? 1 : 0,
                    Target = 1,
                    IsComplete = ok
                });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        new("ach_soloboss", "Lone Wolf", "Kill a boss all by yourself.", "Bosses & Biomes", 1f, false, p =>
        {
            float val = GetStat(p, "BossKillSolo");
            bool ok = val > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Solo Boss Kill", DisplayText = ok ? "Solo Boss Victory Achieved" : "Defeat any boss alone", Current = val, Target = 1, IsComplete = ok }
            };
            return (val > 0 ? 1f : 0f, parts);
        }),

        new("ach_multiplayerboss", "Stronger Together", "Kill a boss together with a friend.", "Bosses & Biomes", 1f, false, p =>
        {
            float val = GetStat(p, "BossKillMultiplayer");
            bool ok = val > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Co-op Boss Kill", DisplayText = ok ? "Multiplayer Boss Victory Achieved" : "Defeat any boss in multiplayer", Current = val, Target = 1, IsComplete = ok }
            };
            return (val > 0 ? 1f : 0f, parts);
        }),

        // ==================== EXPLORATION & TRAVEL ====================
        new("ach_arrived", "I Have Arrived!", "Enter the tenth world.", "Exploration & Travel", 1f, true, p =>
        {
            bool ok = p.DateCreated > DateTime.MinValue || p.Worlds.Count > 0 || GetStat(p, "PlayerSpawn") > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Spawn", DisplayText = ok ? "Arrived in the Tenth World" : "Enter a Valheim world", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_explorensew", "The Explorer", "Travel far in all four directions.", "Exploration & Travel", 4f, false, p =>
        {
            var dirs = new (string Stat, string Name)[]
            {
                ("ExploreNorth", "North"), ("ExploreSouth", "South"), ("ExploreEast", "East"), ("ExploreWest", "West")
            };
            var parts = new List<AchievementPartItem>();
            foreach (var (st, name) in dirs)
            {
                bool ok = GetStat(p, st) > 0;
                parts.Add(new() { Name = name, DisplayText = ok ? $"Traveled {name}" : $"Explore far {name}", Current = ok ? 1 : 0, Target = 1, IsComplete = ok });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        new("ach_explorensewnomap", "The Pathfinder", "Travel far in all four directions, without using a map.", "Exploration & Travel", 4f, false, p =>
        {
            var dirs = new (string Stat, string Name)[]
            {
                ("ExploreNorthNoMap", "North (No Map)"), ("ExploreSouthNoMap", "South (No Map)"),
                ("ExploreEastNoMap", "East (No Map)"), ("ExploreWestNoMap", "West (No Map)")
            };
            var parts = new List<AchievementPartItem>();
            foreach (var (st, name) in dirs)
            {
                bool ok = GetStat(p, st) > 0;
                parts.Add(new() { Name = name, DisplayText = ok ? $"Traveled {name}" : $"Explore {name} with no map", Current = ok ? 1 : 0, Target = 1, IsComplete = ok });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        new("ach_grindsail", "The Sailor", "Sail far enough to circle the world twice.", "Exploration & Travel", 80000f, false, p =>
        {
            float val = GetStat(p, "DistanceSail");
            var tiers = new[] { 20000f, 40000f, 60000f, 80000f };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t / 1000f:0} km", DisplayText = ok ? $"Sailed {t / 1000f:0} km" : $"Sail {t / 1000f:0} km ({val / 1000f:0.1}/{t / 1000f:0} km)", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_grindsailhelm", "The Captain", "Sail far enough to circle the world, while manning the helm.", "Exploration & Travel", 40000f, false, p =>
        {
            float val = GetStat(p, "DistanceSailHelm");
            var tiers = new[] { 10000f, 20000f, 30000f, 40000f };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t / 1000f:0} km", DisplayText = ok ? $"Helmed {t / 1000f:0} km" : $"Helm {t / 1000f:0} km ({val / 1000f:0.1}/{t / 1000f:0} km)", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_sailedge", "The Legends Are True", "Sail over the edge of the world.", "Exploration & Travel", 1f, true, p =>
        {
            float val = GetStat(p, "DeathByEdgeOfWorld");
            bool ok = val > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Edge of World", DisplayText = ok ? "Plunged over the World Rim" : "Sail off the edge of the world", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_grindleviathan", "No Time For Snoozing", "Awaken a sea creature.", "Exploration & Travel", 1f, true, p =>
        {
            float val = GetStat(p, "LeviathanSink") + GetStat(p, "LavaLeviathanSink");
            bool ok = val > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Awaken Leviathan", DisplayText = ok ? $"Awakened ({val:0} sunk)" : "Mine barnacles on Leviathan until it submerges", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_grindtreasure", "The Treasure Hunter", "Discover 10 buried treasure chests.", "Exploration & Travel", 10f, false, p =>
        {
            float val = GetStat(p, "TreasureBuriedFound");
            var tiers = new[] { 2, 5, 10 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Chests", DisplayText = ok ? $"{t} buried chests found" : $"Find {t} buried chests ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_grindfish", "The Fisherman", "Catch every kind of fish.", "Exploration & Travel", 12f, false, p =>
        {
            var fish = new (int Idx, string Name)[]
            {
                (1, "Perch"), (2, "Pike"), (3, "Tuna"), (4, "Tetra"),
                (5, "Trollfish"), (6, "Giant Herring"), (7, "Grouper"), (8, "Coral Cod"),
                (9, "Anglerfish"), (10, "Northern Salmon"), (11, "Magmafish"), (12, "Pufferfish")
            };
            var parts = new List<AchievementPartItem>();
            foreach (var (idx, name) in fish)
            {
                float caught = GetFishPickup(p, idx, name);
                bool ok = caught > 0;
                parts.Add(new() { Name = name, DisplayText = ok ? $"{name} ({caught:0} caught)" : $"{name} (0 caught)", Current = caught, Target = 1, IsComplete = ok });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        new("ach_bigfish", "A Catch Worthy of Njord", "Catch a four star fish.", "Exploration & Travel", 1f, false, p =>
        {
            float val = GetStat(p, "FishCaughtTier4") + GetStat(p, "FishCaughtTier5") + GetStat(p, "FishCaughtTier6");
            bool ok = val > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "4-Star Fish", DisplayText = ok ? $"Prize Fish Caught ({val:0})" : "Reel in a 4-star or higher fish", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        // ==================== BUILDING & CRAFTING ====================
        new("ach_buildhouse", "The Homesteader", "Build a house.", "Building & Crafting", 25f, false, p =>
        {
            float val = GetStat(p, "BuiltPiecesNoDebt");
            bool ok = val >= 25 || GetStat(p, "BuildClusterBuilding") > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Shelter", DisplayText = ok ? "Homestead Established" : $"Construct base pieces ({val:0}/25)", Current = Math.Min(val, 25), Target = 25, IsComplete = ok }
            };
            return (ok ? 25f : val, parts);
        }),

        new("ach_buildvillage", "The Architect", "Build a village.", "Building & Crafting", 200f, false, p =>
        {
            float val = Math.Max(GetStat(p, "VillagePointsMax"), GetStat(p, "BuiltPiecesNoDebt"));
            bool ok = val >= 200;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Village", DisplayText = ok ? "Village Founded" : $"Expand village ({val:0}/200)", Current = Math.Min(val, 200), Target = 200, IsComplete = ok }
            };
            return (val, parts);
        }),

        new("ach_grindbuild", "The Builder", "Build 500 pieces.", "Building & Crafting", 500f, false, p =>
        {
            float val = GetStat(p, "BuiltPiecesNoDebt");
            var tiers = new[] { 100, 250, 500 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Pieces", DisplayText = ok ? $"{t} pieces placed" : $"Place {t} pieces ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_buildhigh", "Mighty Halls", "Raise a very tall structure.", "Building & Crafting", 30f, false, p =>
        {
            float val = GetStat(p, "MaxBuildingHeight");
            bool ok = val >= 30;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "30m Height", DisplayText = ok ? $"Tower Height Reached ({val:0.0}m)" : $"Build to 30m height ({val:0.0}m/30m)", Current = Math.Min(val, 30), Target = 30, IsComplete = ok }
            };
            return (val, parts);
        }),

        new("ach_buildhighworld", "Top of the World", "Build something very high up.", "Building & Crafting", 100f, false, p =>
        {
            float val = GetStat(p, "MaxBuildingHeightWorld");
            bool ok = val >= 100;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "100m Altitude", DisplayText = ok ? $"Summit Peak Reached ({val:0.0}m)" : $"Build at 100m altitude ({val:0.0}m/100m)", Current = Math.Min(val, 100), Target = 100, IsComplete = ok }
            };
            return (val, parts);
        }),

        new("ach_allbuildpieces", "The Carpenter", "Build everything.", "Building & Crafting", 10f, false, p =>
        {
            var clusters = new (string Stat, string Name)[]
            {
                ("BuildClusterBuilding", "Building"), ("BuildClusterFloor", "Floors"), ("BuildClusterWall", "Walls"),
                ("BuildClusterRoof", "Roofs"), ("BuildClusterFurniture", "Furniture"), ("BuildClusterLighting", "Lighting"),
                ("BuildClusterDecor", "Decor"), ("BuildClusterStorage", "Storage"), ("BuildClusterCrafting", "Crafting"),
                ("BuildClusterFood", "Kitchen")
            };
            var parts = new List<AchievementPartItem>();
            foreach (var (st, name) in clusters)
            {
                bool ok = GetStat(p, st) > 0;
                parts.Add(new() { Name = name, DisplayText = ok ? $"{name} Built" : $"Build {name}", Current = ok ? 1 : 0, Target = 1, IsComplete = ok });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        new("ach_grindcomfort", "Comfort is King", "Reach a comfort level of 20.", "Building & Crafting", 20f, false, p =>
        {
            float val = GetStat(p, "MaxComfort");
            var tiers = new[] { 5, 10, 15, 20 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"Comfort {t}", DisplayText = ok ? $"Comfort {t} Reached" : $"Reach Comfort {t} ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_grindtrees", "The Lumberjack", "Cut down 500 trees.", "Building & Crafting", 500f, false, p =>
        {
            float val = Math.Max(GetStat(p, "Tree"), GetStat(p, "TreeChops"));
            var tiers = new[] { 100, 250, 500 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Trees", DisplayText = ok ? $"{t} trees cut" : $"Fell {t} trees ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_grindharvest", "The Farmer", "Harvest 500 crops.", "Building & Crafting", 500f, false, p =>
        {
            float val = GetStat(p, "HarvestCrop");
            var tiers = new[] { 100, 250, 500 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Crops", DisplayText = ok ? $"{t} crops harvested" : $"Harvest {t} crops ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_grindhoney", "The Beekeeper", "Harvest 500 honey.", "Building & Crafting", 500f, false, p =>
        {
            float val = GetStat(p, "BeesHarvested");
            var tiers = new[] { 100, 250, 500 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Honey", DisplayText = ok ? $"{t} honey gathered" : $"Gather {t} honey ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_grindcook", "The Cook", "Cook 100 dishes.", "Building & Crafting", 100f, false, p =>
        {
            float val = GetStat(p, "CraftFood");
            var tiers = new[] { 25, 50, 100 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Dishes", DisplayText = ok ? $"{t} dishes cooked" : $"Cook {t} dishes ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_allfoodcooked", "The Master Chef", "Cook every kind of dish.", "Building & Crafting", 20f, false, p =>
        {
            float val = GetStat(p, "CraftFood");
            bool ok = val >= 20;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Master Culinary", DisplayText = ok ? "Master Chef Culinary Unlocked" : $"Cook culinary recipes ({val:0}/20)", Current = Math.Min(val, 20), Target = 20, IsComplete = ok }
            };
            return (val, parts);
        }),

        new("ach_allitemcraft", "The Artisan", "Craft every kind of item.", "Building & Crafting", 100f, false, p =>
        {
            float val = GetStat(p, "Crafts");
            var tiers = new[] { 25, 50, 100 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Crafts", DisplayText = ok ? $"{t} items crafted" : $"Craft {t} items ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_allweaponcraft", "The Blacksmith", "Craft every kind of weapon.", "Building & Crafting", 25f, false, p =>
        {
            float val = GetStat(p, "CraftWeapon");
            bool ok = val >= 25;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Weapons", DisplayText = ok ? "Armory Mastered" : $"Forge weapons ({val:0}/25)", Current = Math.Min(val, 25), Target = 25, IsComplete = ok }
            };
            return (val, parts);
        }),

        new("ach_builddyrnwyn", "The Chosen One", "Assemble Dyrnwyn.", "Building & Crafting", 1f, true, p =>
        {
            bool hasDyrnwyn = p.Inventory.Any(i => i.PrefabName.Contains("Dyrnwyn", StringComparison.OrdinalIgnoreCase)) ||
                              p.ItemPickups.Keys.Any(k => k.Contains("Dyrnwyn", StringComparison.OrdinalIgnoreCase));
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Dyrnwyn", DisplayText = hasDyrnwyn ? "Dyrnwyn Assembled" : "Forge the mythical flame blade Dyrnwyn", Current = hasDyrnwyn ? 1 : 0, Target = 1, IsComplete = hasDyrnwyn }
            };
            return (hasDyrnwyn ? 1f : 0f, parts);
        }),

        // ==================== SURVIVAL & COMBAT ====================
        new("ach_grinddays", "The Survivor", "Survive for 30 consecutive days.", "Survival & Combat", 30f, false, p =>
        {
            float val = Math.Max(p.TotalDaysSurvived, p.CurrentDaysAlive);
            var tiers = new[] { 10, 20, 30 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"Day {t}", DisplayText = ok ? $"Survived {t} days" : $"Survive {t} days ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_grindeat", "No Adventuring On an Empty Stomach", "Eat 500 items of food.", "Survival & Combat", 500f, false, p =>
        {
            float val = GetStat(p, "FoodEaten");
            var tiers = new[] { 100, 250, 500 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Meals", DisplayText = ok ? $"{t} meals eaten" : $"Eat {t} meals ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }),

        new("ach_allfoodeaten", "The Gourmet", "Eat every kind of edible item.", "Survival & Combat", 25f, false, p =>
        {
            float val = GetStat(p, "FoodEaten");
            bool ok = val >= 25;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Gourmet", DisplayText = ok ? "Gourmet Viking Feasts Completed" : $"Sample distinct foods ({Math.Min(val, 25):0}/25)", Current = Math.Min(val, 25), Target = 25, IsComplete = ok }
            };
            return (val, parts);
        }),

        new("ach_grindforager", "The Forager", "Pick 250 berries and 250 mushrooms.", "Survival & Combat", 500f, false, p =>
        {
            float berries = GetStat(p, "HarvestBerry");
            float mushrooms = GetStat(p, "HarvestMushroom");
            float total = berries + mushrooms;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Berries", DisplayText = berries >= 250 ? $"250 Berries Picked" : $"Pick berries ({berries:0}/250)", Current = Math.Min(berries, 250), Target = 250, IsComplete = berries >= 250 },
                new() { Name = "Mushrooms", DisplayText = mushrooms >= 250 ? $"250 Mushrooms Picked" : $"Pick mushrooms ({mushrooms:0}/250)", Current = Math.Min(mushrooms, 250), Target = 250, IsComplete = mushrooms >= 250 }
            };
            return (total, parts);
        }),

        new("ach_killallcreatures", "The Hunter", "Kill every kind of creature.", "Survival & Combat", 40f, false, p =>
        {
            float speciesCount = p.EnemyKillsByType.Count(k => k.Value > 0);
            if (speciesCount == 0) speciesCount = Math.Min(p.TotalKills, 40);
            var tiers = new[] { 10, 20, 30, 40 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = speciesCount >= t;
                parts.Add(new() { Name = $"{t} Species", DisplayText = ok ? $"{t} creature species slain" : $"Slay {t} creature species ({speciesCount:0}/{t})", Current = Math.Min(speciesCount, t), Target = t, IsComplete = ok });
            }
            return (speciesCount, parts);
        }),

        new("ach_killallcreatureshard", "The Master Hunter", "Kill every kind of creature on hard difficulty.", "Survival & Combat", 40f, false, p =>
        {
            float speciesCount = p.EnemyKillsByType.Count(k => k.Value > 0);
            bool ok = speciesCount >= 40;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Hard Hunter", DisplayText = ok ? "Master Hunter Champion" : $"Slay creature species on hard ({speciesCount:0}/40)", Current = Math.Min(speciesCount, 40), Target = 40, IsComplete = ok }
            };
            return (speciesCount, parts);
        }),

        new("ach_findalltrophies", "The Trophy Collector", "Collect all trophies.", "Survival & Combat", 25f, false, p =>
        {
            int trophies = p.Compendium.Trophies.Count;
            if (trophies == 0) trophies = p.Inventory.Count(i => i.PrefabName.StartsWith("Trophy", StringComparison.OrdinalIgnoreCase));
            var tiers = new[] { 5, 10, 20, 25 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = trophies >= t;
                parts.Add(new() { Name = $"{t} Trophies", DisplayText = ok ? $"{t} trophies collected" : $"Mount {t} trophies ({trophies}/{t})", Current = Math.Min(trophies, t), Target = t, IsComplete = ok });
            }
            return (trophies, parts);
        }),

        // ==================== MORTALITY ====================
        new("ach_firstdeath", "The First of Many", "Meet your end, then prepare to do it all again...", "Mortality", 1f, true, p =>
        {
            bool ok = p.TotalDeaths >= 1;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "First Death", DisplayText = ok ? "First Grave Planted" : "Experience mortality", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_deathbytree", "Accidents Happen", "Get killed by a tree.", "Mortality", 1f, true, p =>
        {
            float val = GetStat(p, "DeathByTree");
            bool ok = val > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Tree Fall", DisplayText = ok ? "Crushed by Falling Timber" : "Get felled by a falling tree", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_deathbytreeall", "That Can't Be an Accident", "Get killed by every kind of tree.", "Mortality", 5f, true, p =>
        {
            var treeTypes = new[] { "Beech", "Birch", "Oak", "Pine", "Fir" };
            float count = 0;
            var parts = new List<AchievementPartItem>();
            foreach (var t in treeTypes)
            {
                bool ok = GetStat(p, $"Tree{t}") > 0 && GetStat(p, "DeathByTree") > 0;
                if (ok) count++;
                parts.Add(new() { Name = t, DisplayText = ok ? $"Killed by {t}" : $"Fall to {t} tree", Current = ok ? 1 : 0, Target = 1, IsComplete = ok });
            }
            return (count, parts);
        }),

        new("ach_deathbyobliterator", "Obliterated", "You stood a bit too close.", "Mortality", 1f, true, p =>
        {
            float val = GetStat(p, "DeathByIncinerator");
            bool ok = val > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Obliterator", DisplayText = ok ? "Vaporized by Thor's Lightning" : "Trigger lightning near Obliterator", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_deathbyalltypes", "Are You Alright?", "Die in every way possible.", "Mortality", 10f, true, p =>
        {
            var causes = new (string Stat, string Name)[]
            {
                ("DeathByTree", "Tree Fall"), ("DeathByFall", "High Fall"), ("DeathByDrowning", "Drowning"),
                ("DeathByBurning", "Burning"), ("DeathByFreezing", "Freezing"), ("DeathByPoisoned", "Poison"),
                ("DeathBySmoke", "Smoke"), ("DeathByEdgeOfWorld", "Edge of World"), ("DeathByImpact", "Cart / Rock"),
                ("DeathByIncinerator", "Obliterator")
            };
            var parts = new List<AchievementPartItem>();
            foreach (var (st, name) in causes)
            {
                bool ok = GetStat(p, st) > 0;
                parts.Add(new() { Name = name, DisplayText = ok ? $"Experienced {name}" : $"Face {name}", Current = ok ? 1 : 0, Target = 1, IsComplete = ok });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        // ==================== MILESTONE ====================
        new("ach_childofodin", "Child of Odin", "Embody the spirits of the Toughest Viking, Master Hunter, Survivor and Pathfinder.", "Milestone", 4f, false, p =>
        {
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Toughest Viking", DisplayText = "All Bosses (Hard)", Current = 0, Target = 1, IsComplete = false },
                new() { Name = "Master Hunter", DisplayText = "40 Creature Species Slain", Current = Math.Min(p.EnemyKillsByType.Count, 40), Target = 40, IsComplete = p.EnemyKillsByType.Count >= 40 },
                new() { Name = "Survivor", DisplayText = "30 Consecutive Days Alive", Current = Math.Min(Math.Max(p.TotalDaysSurvived, p.CurrentDaysAlive), 30), Target = 30, IsComplete = Math.Max(p.TotalDaysSurvived, p.CurrentDaysAlive) >= 30 },
                new() { Name = "Pathfinder", DisplayText = "4 Directions Explored (No Map)", Current = 0, Target = 4, IsComplete = false }
            };
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        new("ach_kingsqueens", "Kings and Queens of Valheim", "Embody the spirits of the Viking, Hunter, Artisan, Master Chef, Carpenter and the Explorer.", "Milestone", 6f, false, p =>
        {
            bool vik = CheckBoss(p, "eikthyr") > 0 && CheckBoss(p, "elder") > 0;
            bool hunt = p.TotalKills >= 50;
            bool art = GetStat(p, "Crafts") >= 25;
            bool chef = GetStat(p, "CraftFood") >= 25;
            bool carp = GetStat(p, "BuiltPiecesNoDebt") >= 100;
            bool exp = GetStat(p, "DistanceSail") >= 10000;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Viking", DisplayText = vik ? "Viking Slain Foes" : "Forsaken Slayer", Current = vik ? 1 : 0, Target = 1, IsComplete = vik },
                new() { Name = "Hunter", DisplayText = hunt ? "Hunter Slain Beasts" : "Creature Hunter", Current = hunt ? 1 : 0, Target = 1, IsComplete = hunt },
                new() { Name = "Artisan", DisplayText = art ? "Artisan Craftsman" : "Tool & Item Crafter", Current = art ? 1 : 0, Target = 1, IsComplete = art },
                new() { Name = "Master Chef", DisplayText = chef ? "Master Chef Culinary" : "Food Preparation", Current = chef ? 1 : 0, Target = 1, IsComplete = chef },
                new() { Name = "Carpenter", DisplayText = carp ? "Carpenter Architecture" : "Piece Placement", Current = carp ? 1 : 0, Target = 1, IsComplete = carp },
                new() { Name = "Explorer", DisplayText = exp ? "Explorer Horizons" : "Ocean Explorer", Current = exp ? 1 : 0, Target = 1, IsComplete = exp }
            };
            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        new("ach_everyachievement", "The Most Worthy", "Unlock every other achievement.", "Milestone", 50f, false, p =>
        {
            int unlocked = p.Achievements.Count(a => a.IsCompleted);
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "50 Achievements", DisplayText = $"{unlocked} Achievements Unlocked", Current = unlocked, Target = 50, IsComplete = unlocked >= 50 }
            };
            return (unlocked, parts);
        })
    };

    public static void Evaluate(CharacterProfile profile)
    {
        profile.Achievements.Clear();

        foreach (var rule in Rules)
        {
            var (progress, parts) = rule.Evaluate(profile);
            var done = parts.Where(pt => pt.IsComplete).Select(pt => pt.DisplayText).ToList();
            var left = parts.Where(pt => !pt.IsComplete).Select(pt => pt.DisplayText).ToList();

            profile.Achievements.Add(new AchievementItem
            {
                Id = rule.Id,
                Title = rule.Title,
                Description = rule.Description,
                Category = rule.Category,
                IsHidden = rule.IsHidden,
                CurrentProgress = progress,
                TargetProgress = rule.Target,
                Parts = parts,
                CompletedParts = done,
                RemainingParts = left
            });
        }
    }

    private static float GetStat(CharacterProfile profile, string statName)
    {
        var stat = profile.Stats.FirstOrDefault(s => (s.DifficultyIndex == 0 || s.DifficultyIndex == 4) &&
                                                     s.Name.Replace(" ", "").Equals(statName, StringComparison.OrdinalIgnoreCase));
        if (stat != null && stat.RawValue > 0) return stat.RawValue;

        var anyStat = profile.Stats.FirstOrDefault(s => s.Name.Replace(" ", "").Equals(statName, StringComparison.OrdinalIgnoreCase));
        return anyStat?.RawValue ?? 0f;
    }

    private static bool CheckBossDifficulty(CharacterProfile profile, string bossKey, int minDifficulty)
    {
        if (CheckBoss(profile, bossKey) <= 0) return false;
        // Check if boss kill exists in difficulty >= minDifficulty
        return profile.Stats.Any(s => s.DifficultyIndex >= minDifficulty && s.Name.Contains("Boss", StringComparison.OrdinalIgnoreCase) && s.RawValue > 0);
    }

    private record BossDefinition(
        string[] Trophies,
        string[] EnemyKeys,
        string[] WorldKeys,
        string[] GuardianPowers,
        string[] Stats
    );

    private static readonly Dictionary<string, BossDefinition> BossDefinitions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["eikthyr"] = new(
            Trophies: new[] { "TrophyEikthyr" },
            EnemyKeys: new[] { "$enemy_eikthyr", "eikthyr" },
            WorldKeys: new[] { "defeated_eikthyr" },
            GuardianPowers: new[] { "GP_Eikthyr", "eikthyr" },
            Stats: new[] { "SetPowerEikthyr", "UsePowerEikthyr" }
        ),
        ["elder"] = new(
            Trophies: new[] { "TrophyTheElder" },
            EnemyKeys: new[] { "$enemy_gdking", "gd_king", "gdking", "theelder" },
            WorldKeys: new[] { "defeated_gdking", "defeated_elder", "defeated_theelder" },
            GuardianPowers: new[] { "GP_TheElder", "GP_Elder", "elder" },
            Stats: new[] { "SetPowerElder", "UsePowerElder" }
        ),
        ["theelder"] = new(
            Trophies: new[] { "TrophyTheElder" },
            EnemyKeys: new[] { "$enemy_gdking", "gd_king", "gdking", "theelder" },
            WorldKeys: new[] { "defeated_gdking", "defeated_elder", "defeated_theelder" },
            GuardianPowers: new[] { "GP_TheElder", "GP_Elder", "elder" },
            Stats: new[] { "SetPowerElder", "UsePowerElder" }
        ),
        ["bonemass"] = new(
            Trophies: new[] { "TrophyBonemass" },
            EnemyKeys: new[] { "$enemy_bonemass", "bonemass" },
            WorldKeys: new[] { "defeated_bonemass" },
            GuardianPowers: new[] { "GP_Bonemass", "bonemass" },
            Stats: new[] { "SetPowerBonemass", "UsePowerBonemass" }
        ),
        ["moder"] = new(
            Trophies: new[] { "TrophyDragonQueen" },
            EnemyKeys: new[] { "$enemy_dragon", "dragon", "moder" },
            WorldKeys: new[] { "defeated_dragon", "defeated_moder" },
            GuardianPowers: new[] { "GP_Moder", "moder" },
            Stats: new[] { "SetPowerModer", "UsePowerModer" }
        ),
        ["yagluth"] = new(
            Trophies: new[] { "TrophyGoblinKing", "TrophyYagluth" },
            EnemyKeys: new[] { "$enemy_goblinking", "goblinking", "$enemy_yagluth", "yagluth" },
            WorldKeys: new[] { "defeated_goblinking", "defeated_yagluth" },
            GuardianPowers: new[] { "GP_Yagluth", "yagluth" },
            Stats: new[] { "SetPowerYagluth", "UsePowerYagluth" }
        ),
        ["queen"] = new(
            Trophies: new[] { "TrophySeekerQueen" },
            EnemyKeys: new[] { "$enemy_seekerqueen", "seekerqueen" },
            WorldKeys: new[] { "defeated_queen", "defeated_seekerqueen" },
            GuardianPowers: new[] { "GP_Queen", "seekerqueen" },
            Stats: new[] { "SetPowerQueen", "UsePowerQueen" }
        ),
        ["seekerqueen"] = new(
            Trophies: new[] { "TrophySeekerQueen" },
            EnemyKeys: new[] { "$enemy_seekerqueen", "seekerqueen" },
            WorldKeys: new[] { "defeated_queen", "defeated_seekerqueen" },
            GuardianPowers: new[] { "GP_Queen", "seekerqueen" },
            Stats: new[] { "SetPowerQueen", "UsePowerQueen" }
        ),
        ["fader"] = new(
            Trophies: new[] { "TrophyFader" },
            EnemyKeys: new[] { "$enemy_fader", "fader" },
            WorldKeys: new[] { "defeated_fader", "defeated_ashlands" },
            GuardianPowers: new[] { "GP_Fader", "fader", "GP_Ashlands", "ashlands" },
            Stats: new[] { "SetPowerFader", "UsePowerFader", "SetPowerAshlands", "UsePowerAshlands" }
        ),
        ["ashlands"] = new(
            Trophies: new[] { "TrophyFader" },
            EnemyKeys: new[] { "$enemy_fader", "fader" },
            WorldKeys: new[] { "defeated_fader", "defeated_ashlands" },
            GuardianPowers: new[] { "GP_Fader", "fader", "GP_Ashlands", "ashlands" },
            Stats: new[] { "SetPowerFader", "UsePowerFader", "SetPowerAshlands", "UsePowerAshlands" }
        ),
        ["frozenking"] = new(
            Trophies: new[] { "TrophyDeepNorth" },
            EnemyKeys: new[] { "$enemy_kall", "kall", "$enemy_frozenking", "frozenking" },
            WorldKeys: new[] { "defeated_kall", "defeated_frozenking" },
            GuardianPowers: new[] { "GP_DeepNorth", "deepnorth" },
            Stats: new[] { "SetPowerDeepNorth", "UsePowerDeepNorth" }
        )
    };

    private static float CheckBoss(CharacterProfile profile, string bossKey)
    {
        if (BossDefinitions.TryGetValue(bossKey, out var def))
        {
            // 1. Enemy kills by type
            foreach (var e in def.EnemyKeys)
            {
                if (profile.EnemyKillsByType.TryGetValue(e, out float kills) && kills > 0)
                {
                    return kills;
                }
            }
            foreach (var kvp in profile.EnemyKillsByType)
            {
                if (kvp.Value > 0 && def.EnemyKeys.Any(e => kvp.Key.Equals(e, StringComparison.OrdinalIgnoreCase)))
                {
                    return kvp.Value;
                }
            }

            // 2. Trophies in compendium
            foreach (var t in def.Trophies)
            {
                if (profile.Compendium.Trophies.Any(ct => ct.Equals(t, StringComparison.OrdinalIgnoreCase)))
                {
                    return 1f;
                }
            }

            // 3. Trophies in inventory
            if (profile.Inventory.Any(i => def.Trophies.Any(t => i.PrefabName.Equals(t, StringComparison.OrdinalIgnoreCase))))
            {
                return 1f;
            }

            // 4. Known world keys
            foreach (var wk in def.WorldKeys)
            {
                if (profile.KnownWorldKeys.TryGetValue(wk, out float val) && val > 0)
                {
                    return 1f;
                }
                if (profile.KnownWorldKeys.Keys.Any(k => k.Equals(wk, StringComparison.OrdinalIgnoreCase)))
                {
                    return 1f;
                }
            }

            // 5. Guardian power
            if (def.GuardianPowers.Any(p => profile.GuardianPower.Contains(p, StringComparison.OrdinalIgnoreCase)))
            {
                return 1f;
            }

            // 6. Stats
            foreach (var s in def.Stats)
            {
                float statVal = GetStat(profile, s);
                if (statVal > 0) return statVal;
            }

            return 0f;
        }

        // Generic fallback
        if (profile.Compendium.Trophies.Any(t => t.Equals(bossKey, StringComparison.OrdinalIgnoreCase))) return 1f;
        if (profile.GuardianPower.Equals(bossKey, StringComparison.OrdinalIgnoreCase)) return 1f;

        float genericKills = GetStat(profile, $"SetPower{bossKey}") + GetStat(profile, $"UsePower{bossKey}");
        return genericKills > 0 ? genericKills : 0f;
    }

    private static float GetEnemyKills(CharacterProfile profile, string enemyKey)
    {
        float maxKills = 0f;
        string search = enemyKey.ToLowerInvariant();

        foreach (var kvp in profile.EnemyKillsByType)
        {
            string clean = kvp.Key.Replace("$enemy_", "").Replace("$", "").ToLowerInvariant();
            if (clean.Equals(search, StringComparison.OrdinalIgnoreCase) ||
                clean.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                if (kvp.Value > maxKills) maxKills = kvp.Value;
            }
        }

        if (maxKills == 0f)
        {
            foreach (var s in profile.Stats)
            {
                if (s.Category == "Enemy Kills" && s.RawValue > 0)
                {
                    string clean = System.Text.RegularExpressions.Regex.Replace(s.Name, "<.*?>", string.Empty).Trim();
                    if (clean.Contains(enemyKey, StringComparison.OrdinalIgnoreCase))
                    {
                        if (s.RawValue > maxKills) maxKills = s.RawValue;
                    }
                }
            }

            if (maxKills == 0f)
            {
                float statKill = GetStat(profile, enemyKey);
                if (statKill > 0) maxKills = statKill;
            }
        }

        return maxKills;
    }


    private static float GetFishPickup(CharacterProfile profile, int fishIndex, string fishName)
    {
        float max = 0f;
        string key1 = $"animal_fish{fishIndex}";
        string key2 = $"$animal_fish{fishIndex}";
        string key3 = $"fish{fishIndex}";
        string nameSearch = fishName.ToLowerInvariant();

        foreach (var kvp in profile.ItemPickups)
        {
            string k = kvp.Key.ToLowerInvariant();
            if (k == key1 || k == key2 || k == key3 || k.Contains(nameSearch))
            {
                if (kvp.Value > max) max = kvp.Value;
            }
        }

        if (max == 0f)
        {
            if (profile.Inventory.Any(i => i.PrefabName.Contains($"Fish{fishIndex}", StringComparison.OrdinalIgnoreCase) ||
                                           i.DisplayName.Contains(fishName, StringComparison.OrdinalIgnoreCase)))
            {
                max = 1f;
            }
            else if (profile.Compendium.Uniques.Any(u => u.Contains($"Fish{fishIndex}", StringComparison.OrdinalIgnoreCase)))
            {
                max = 1f;
            }
        }

        return max;
    }
}
