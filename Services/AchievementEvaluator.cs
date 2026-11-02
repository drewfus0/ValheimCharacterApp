using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ValheimCharacterApp.Models;

namespace ValheimCharacterApp.Services;

public static class AchievementEvaluator
{
    private const int BucketAny = 1;
    private const int BucketNormal = 6;
    private const int BucketHard = 7;

    private sealed record AchRule(
        string Id,
        string Title,
        string Description,
        string Category,
        Func<float> GetTarget,
        bool IsHidden,
        Func<CharacterProfile, Dictionary<string, AchievementItem>, (float Progress, List<AchievementPartItem> Parts)> Evaluate
    );

    private sealed record SingleBossSpec(
        string AchId,
        string Title,
        string Description,
        string Token,
        string HintText,
        string LegacyKey
    );

    private static readonly SingleBossSpec[] IndividualBosses =
    {
        new("ach_boss1eikthyr", "Eikthyr", "Defeat the Lightning Stag.", "$enemy_eikthyr", "Summon with 2 Deer Trophies in Meadows", "eikthyr"),
        new("ach_boss2elder", "The Elder", "Defeat the Living Forest.", "$enemy_gdking", "Burn 3 Ancient Seeds in Black Forest", "elder"),
        new("ach_boss3bonemass", "Bonemass", "Defeat the Writhing Dead.", "$enemy_bonemass", "Offer 10 Withered Bones in Swamp", "bonemass"),
        new("ach_boss4moder", "Moder", "Defeat the Dragon Mother.", "$enemy_dragon", "Offer 3 Dragon Eggs on Mountain Peak", "moder"),
        new("ach_boss5yagluth", "Yagluth", "Defeat the Twisted Soul.", "$enemy_goblinking", "Offer 5 Fuling Totems in Plains", "yagluth"),
        new("ach_boss6queen", "The Seeker Queen", "Defeat the Crawling Matriarch.", "$enemy_seekerqueen", "Breach Infested Citadel in Mistlands", "queen"),
        new("ach_boss7fader", "Fader", "Defeat the Emerald Flame.", "$enemy_fader", "Ring 3 Bells at Ashlands Altar", "fader"),
        new("ach_boss8frozenking", "Kall Fimbulbringer", "Defeat the Shackled One.", "$enemy_frozenking_p3", "Defeat Kall Fimbulbringer (Phase 3) in Deep North", "frozenking")
    };

    private static DifficultyStatSet? GetBucket(CharacterProfile p, int bucketIndex)
    {
        if (p.DifficultySets.Count > bucketIndex)
        {
            return p.DifficultySets[bucketIndex];
        }
        // Fallback for pre-1.0 legacy saves (SaveVersion < 46) that only had 1 stat block
        if (p.SaveVersion < 46 && p.DifficultySets.Count > 0 && bucketIndex == BucketAny)
        {
            return p.DifficultySets[0];
        }
        return null;
    }

    private static float GetBucketStatByIndex(CharacterProfile p, int bucketIndex, int statIdx)
    {
        var set = GetBucket(p, bucketIndex);
        if (set != null && statIdx >= 0 && statIdx < set.Stats.Length)
        {
            return set.Stats[statIdx];
        }
        return 0f;
    }

    private static float GetBucketStat(CharacterProfile p, int bucketIndex, string statName)
    {
        int idx = FchParser.GetStatIndex(statName);
        if (idx < 0) return 0f;
        return GetBucketStatByIndex(p, bucketIndex, idx);
    }

    private static float GetDictCount(Dictionary<string, float>? dict, string token)
    {
        if (dict == null || string.IsNullOrEmpty(token)) return 0f;
        return dict.TryGetValue(token, out float val) ? val : 0f;
    }

    private static (float Progress, List<AchievementPartItem> Parts) EvaluateChecklist(
        IReadOnlyList<ValheimGameData.TokenEntry> universe,
        Dictionary<string, float>? doneDict,
        string actionVerb = "Done")
    {
        if (universe.Count == 0)
        {
            return (0f, new List<AchievementPartItem>());
        }

        var missing = new List<AchievementPartItem>(universe.Count);
        var completed = new List<AchievementPartItem>(universe.Count);

        for (int i = 0; i < universe.Count; i++)
        {
            var entry = universe[i];
            float count = GetDictCount(doneDict, entry.Token);
            bool ok = count > 0f;

            string display = ok
                ? (count > 1f ? $"{entry.Name} (×{count:N0})" : entry.Name)
                : (!string.IsNullOrEmpty(entry.Biome) ? $"{entry.Name} • {entry.Biome}" : entry.Name);

            string tip = !string.IsNullOrEmpty(entry.Biome)
                ? $"{entry.Name} ({entry.Token}) — Biome: {entry.Biome}{(ok ? $" • {actionVerb}: {count:N0}" : " • Missing")}"
                : $"{entry.Name} ({entry.Token}){(ok ? $" • {actionVerb}: {count:N0}" : " • Missing")}";

            var part = new AchievementPartItem
            {
                Name = entry.Name,
                DisplayText = display,
                Biome = entry.Biome,
                TooltipText = tip,
                Current = count,
                Target = 1f,
                IsComplete = ok
            };

            if (ok) completed.Add(part);
            else missing.Add(part);
        }

        // Put missing items first (already sorted by earliest biome -> name) so the player immediately sees what to do next!
        var combined = new List<AchievementPartItem>(missing.Count + completed.Count);
        combined.AddRange(missing);
        combined.AddRange(completed);
        return (completed.Count, combined);
    }

    private static bool CheckLegacyBossFallback(CharacterProfile p, string legacyKey)
    {
        if (p.SaveVersion >= 46) return false;
        return legacyKey switch
        {
            "eikthyr" => p.Compendium.Trophies.Contains("TrophyEikthyr") || p.KnownWorldKeys.ContainsKey("defeated_eikthyr"),
            "elder" => p.Compendium.Trophies.Contains("TrophyTheElder") || p.KnownWorldKeys.ContainsKey("defeated_gdking"),
            "bonemass" => p.Compendium.Trophies.Contains("TrophyBonemass") || p.KnownWorldKeys.ContainsKey("defeated_bonemass"),
            "moder" => p.Compendium.Trophies.Contains("TrophyDragonQueen") || p.KnownWorldKeys.ContainsKey("defeated_dragon"),
            "yagluth" => p.Compendium.Trophies.Contains("TrophyGoblinKing") || p.KnownWorldKeys.ContainsKey("defeated_goblinking"),
            "queen" => p.Compendium.Trophies.Contains("TrophySeekerQueen") || p.KnownWorldKeys.ContainsKey("defeated_queen"),
            "fader" => p.Compendium.Trophies.Contains("TrophyFader") || p.KnownWorldKeys.ContainsKey("defeated_fader"),
            _ => false
        };
    }

    private static List<AchRule>? _rules;

    private static List<AchRule> GetRules()
    {
        if (_rules != null) return _rules;

        var gd = ValheimGameData.Instance;
        var list = new List<AchRule>(56);

        // ==================== BOSSES & BIOMES ====================
        foreach (var spec in IndividualBosses)
        {
            var captured = spec;
            list.Add(new AchRule(captured.AchId, captured.Title, captured.Description, "Bosses & Biomes", () => 1f, true, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                float kills = GetDictCount(anySet?.EnemyKillsTotal, captured.Token);
                if (kills <= 0f && CheckLegacyBossFallback(p, captured.LegacyKey)) kills = 1f;
                bool ok = kills > 0f;
                var parts = new List<AchievementPartItem>
                {
                    new()
                    {
                        Name = captured.Title,
                        DisplayText = ok ? $"{captured.Title} Slain (×{kills:N0})" : captured.HintText,
                        TooltipText = $"{captured.Title} ({captured.Token})",
                        Current = ok ? 1f : 0f,
                        Target = 1f,
                        IsComplete = ok
                    }
                };
                return (ok ? 1f : 0f, parts);
            }));
        }

        list.Add(new AchRule("ach_allbosses", "The Viking", "Defeat all bosses on any difficulty.", "Bosses & Biomes",
            () => Math.Max(8, gd.Bosses.Count), false, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.Bosses, anySet?.EnemyKillsTotal, "Kills");
            }));

        list.Add(new AchRule("ach_allbossesnormal", "The Tough Viking", "Defeat all bosses on normal difficulty or higher.", "Bosses & Biomes",
            () => Math.Max(8, gd.Bosses.Count), false, (p, _) =>
            {
                var normalSet = GetBucket(p, BucketNormal);
                return EvaluateChecklist(gd.Bosses, normalSet?.EnemyKillsTotal, "Normal+ Kills");
            }));

        list.Add(new AchRule("ach_allbosseshard", "The Toughest Viking", "Defeat all bosses on hard difficulty.", "Bosses & Biomes",
            () => Math.Max(8, gd.Bosses.Count), false, (p, _) =>
            {
                var hardSet = GetBucket(p, BucketHard);
                return EvaluateChecklist(gd.Bosses, hardSet?.EnemyKillsTotal, "Hard Kills");
            }));

        list.Add(new AchRule("ach_allbossesunarmed", "The Pugilist", "Defeat all bosses using only your fists.", "Bosses & Biomes",
            () => Math.Max(8, gd.Bosses.Count), false, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.Bosses, anySet?.EnemyKillsUnarmed, "Unarmed Kills");
            }));

        list.Add(new AchRule("ach_allminibosses", "Odin is Pleased", "Defeat all minibosses.", "Bosses & Biomes",
            () => Math.Max(5, gd.Minibosses.Count), false, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.Minibosses, anySet?.EnemyKillsTotal, "Kills");
            }));

        list.Add(new AchRule("ach_soloboss", "Lone Wolf", "Kill a boss all by yourself.", "Bosses & Biomes", () => 1f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "BossKillSolo");
            bool ok = val > 0f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Solo Boss Kill", DisplayText = ok ? $"Solo Boss Victory ({val:N0})" : "Defeat any boss alone", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }));

        list.Add(new AchRule("ach_multiplayerboss", "Stronger Together", "Kill a boss together with a friend.", "Bosses & Biomes", () => 1f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "BossKillMultiplayer");
            bool ok = val > 0f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Co-op Boss Kill", DisplayText = ok ? $"Multiplayer Boss Victory ({val:N0})" : "Defeat any boss in multiplayer", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }));

        // ==================== EXPLORATION & TRAVEL ====================
        list.Add(new AchRule("ach_arrived", "I Have Arrived!", "Enter the tenth world.", "Exploration & Travel", () => 1f, true, (p, _) =>
        {
            bool ok = GetBucketStat(p, BucketAny, "PlayerSpawn") > 0f || p.Worlds.Count > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Spawn", DisplayText = ok ? "Arrived in the Tenth World" : "Enter a Valheim world", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }));

        list.Add(new AchRule("ach_explorensew", "The Explorer", "Travel far in all four directions.", "Exploration & Travel", () => 4f, false, (p, _) =>
        {
            var dirs = new (string Stat, string Name)[]
            {
                ("ExploreNorth", "North"), ("ExploreSouth", "South"), ("ExploreEast", "East"), ("ExploreWest", "West")
            };
            var parts = new List<AchievementPartItem>(4);
            foreach (var (st, name) in dirs)
            {
                bool ok = GetBucketStat(p, BucketAny, st) > 0f;
                parts.Add(new() { Name = name, DisplayText = ok ? $"Traveled {name}" : $"Explore far {name}", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }));

        list.Add(new AchRule("ach_explorensewnomap", "The Pathfinder", "Travel far in all four directions, without using a map.", "Exploration & Travel", () => 4f, false, (p, _) =>
        {
            var dirs = new (string Stat, string Name)[]
            {
                ("ExploreNorthNoMap", "North (No Map)"), ("ExploreSouthNoMap", "South (No Map)"),
                ("ExploreEastNoMap", "East (No Map)"), ("ExploreWestNoMap", "West (No Map)")
            };
            var parts = new List<AchievementPartItem>(4);
            foreach (var (st, name) in dirs)
            {
                bool ok = GetBucketStat(p, BucketAny, st) > 0f;
                parts.Add(new() { Name = name, DisplayText = ok ? $"Traveled {name}" : $"Explore {name} with no map", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok });
            }
            return (parts.Count(pt => pt.IsComplete), parts);
        }));

        list.Add(new AchRule("ach_grindsail", "The Sailor", "Sail far enough to circle the world twice.", "Exploration & Travel", () => 80000f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "DistanceSail");
            var tiers = new[] { 20000f, 40000f, 60000f, 80000f };
            var parts = new List<AchievementPartItem>(4);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t / 1000f:0} km", DisplayText = ok ? $"Sailed {t / 1000f:0} km" : $"Sail {t / 1000f:0} km ({val / 1000f:0.1}/{t / 1000f:0} km)", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_grindsailhelm", "The Captain", "Sail far enough to circle the world, while manning the helm.", "Exploration & Travel", () => 40000f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "DistanceSailHelm");
            var tiers = new[] { 10000f, 20000f, 30000f, 40000f };
            var parts = new List<AchievementPartItem>(4);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t / 1000f:0} km", DisplayText = ok ? $"Helmed {t / 1000f:0} km" : $"Helm {t / 1000f:0} km ({val / 1000f:0.1}/{t / 1000f:0} km)", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_sailedge", "The Legends Are True", "Sail over the edge of the world.", "Exploration & Travel", () => 1f, true, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "DeathByEdgeOfWorld");
            bool ok = val > 0f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Edge of World", DisplayText = ok ? "Plunged over the World Rim" : "Sail off the edge of the world", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }));

        list.Add(new AchRule("ach_grindleviathan", "No Time For Snoozing", "Awaken a sea creature.", "Exploration & Travel", () => 1f, true, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "LeviathanSink") + GetBucketStat(p, BucketAny, "LavaLeviathanSink");
            bool ok = val > 0f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Awaken Leviathan", DisplayText = ok ? $"Awakened ({val:0} sunk)" : "Mine barnacles on Leviathan until it submerges", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }));

        list.Add(new AchRule("ach_grindtreasure", "The Treasure Hunter", "Discover 10 buried treasure chests.", "Exploration & Travel", () => 10f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "TreasureBuriedFound");
            var tiers = new[] { 2, 5, 10 };
            var parts = new List<AchievementPartItem>(3);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Chests", DisplayText = ok ? $"{t} buried chests found" : $"Find {t} buried chests ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_grindfish", "The Fisherman", "Catch every kind of fish (reeled in).", "Exploration & Travel",
            () => Math.Max(12, gd.Fish.Count), false, (p, _) =>
            {
                // Fish only count when reeled in (pickables table in Bucket 1), NOT when picked up from the ground.
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.Fish, anySet?.PickablesHarvested, "Reeled In");
            }));

        list.Add(new AchRule("ach_bigfish", "A Catch Worthy of Njord", "Catch a four star fish.", "Exploration & Travel", () => 1f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "FishCaughtTier4") +
                        GetBucketStat(p, BucketAny, "FishCaughtTier5") +
                        GetBucketStat(p, BucketAny, "FishCaughtTier6");
            bool ok = val > 0f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "4-Star+ Fish", DisplayText = ok ? $"Prize Fish Reeled In ({val:0})" : "Reel in a quality 4+ fish", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }));

        // ==================== BUILDING & CRAFTING ====================
        list.Add(new AchRule("ach_buildhouse", "The Homesteader", "Build a house.", "Building & Crafting", () => 25f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "BuiltPiecesNoDebt");
            bool ok = val >= 25f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Shelter", DisplayText = ok ? "Homestead Established" : $"Construct base pieces ({val:0}/25)", Current = Math.Min(val, 25f), Target = 25f, IsComplete = ok }
            };
            return (val, parts);
        }));

        list.Add(new AchRule("ach_buildvillage", "The Architect", "Build a village.", "Building & Crafting", () => 200f, false, (p, _) =>
        {
            float val = Math.Max(GetBucketStat(p, BucketAny, "VillagePointsMax"), GetBucketStat(p, BucketAny, "BuiltPiecesNoDebt"));
            bool ok = val >= 200f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Village", DisplayText = ok ? "Village Founded" : $"Expand village ({val:0}/200)", Current = Math.Min(val, 200f), Target = 200f, IsComplete = ok }
            };
            return (val, parts);
        }));

        list.Add(new AchRule("ach_grindbuild", "The Builder", "Build 500 pieces.", "Building & Crafting", () => 500f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "BuiltPiecesNoDebt");
            var tiers = new[] { 100, 250, 500 };
            var parts = new List<AchievementPartItem>(3);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Pieces", DisplayText = ok ? $"{t} pieces placed" : $"Place {t} pieces ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_buildhigh", "Mighty Halls", "Raise a very tall structure.", "Building & Crafting", () => 30f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "MaxBuildingHeight");
            bool ok = val >= 30f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "30m Height", DisplayText = ok ? $"Tower Height Reached ({val:0.0}m)" : $"Build to 30m height ({val:0.0}m/30m)", Current = Math.Min(val, 30f), Target = 30f, IsComplete = ok }
            };
            return (val, parts);
        }));

        list.Add(new AchRule("ach_buildhighworld", "Top of the World", "Build something very high up.", "Building & Crafting", () => 100f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "MaxBuildingHeightWorld");
            bool ok = val >= 100f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "100m Altitude", DisplayText = ok ? $"Summit Peak Reached ({val:0.0}m)" : $"Build at 100m altitude ({val:0.0}m/100m)", Current = Math.Min(val, 100f), Target = 100f, IsComplete = ok }
            };
            return (val, parts);
        }));

        list.Add(new AchRule("ach_allbuildpieces", "The Carpenter", "Build every Hammer piece.", "Building & Crafting",
            () => Math.Max(1, gd.Buildable.Count), false, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.Buildable, anySet?.PiecesBuilt, "Built");
            }));

        list.Add(new AchRule("ach_grindcomfort", "Comfort is King", "Reach a comfort level of 20.", "Building & Crafting", () => 20f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "MaxComfort");
            var tiers = new[] { 5, 10, 15, 20 };
            var parts = new List<AchievementPartItem>(4);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"Comfort {t}", DisplayText = ok ? $"Comfort {t} Reached" : $"Reach Comfort {t} ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_grindtrees", "The Lumberjack", "Cut down 500 trees.", "Building & Crafting", () => 500f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "Tree");
            var tiers = new[] { 100, 250, 500 };
            var parts = new List<AchievementPartItem>(3);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Trees", DisplayText = ok ? $"{t} trees felled" : $"Fell {t} trees ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_grindharvest", "The Farmer", "Harvest 500 crops.", "Building & Crafting", () => 500f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "HarvestCrop");
            var tiers = new[] { 100, 250, 500 };
            var parts = new List<AchievementPartItem>(3);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Crops", DisplayText = ok ? $"{t} crops harvested" : $"Harvest {t} crops ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_grindhoney", "The Beekeeper", "Harvest 500 honey.", "Building & Crafting", () => 500f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "BeesHarvested");
            var tiers = new[] { 100, 250, 500 };
            var parts = new List<AchievementPartItem>(3);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Honey", DisplayText = ok ? $"{t} honey gathered" : $"Gather {t} honey ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_grindcook", "The Cook", "Cook 100 dishes.", "Building & Crafting", () => 100f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "CraftFood") + GetBucketStat(p, BucketAny, "CraftGrill");
            var tiers = new[] { 25, 50, 100 };
            var parts = new List<AchievementPartItem>(3);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Dishes", DisplayText = ok ? $"{t} dishes cooked" : $"Cook {t} dishes ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_allfoodcooked", "The Master Chef", "Cook or craft every kind of dish.", "Building & Crafting",
            () => Math.Max(1, gd.CookedFood.Count), false, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.CookedFood, anySet?.ItemsCrafted, "Cooked");
            }));

        list.Add(new AchRule("ach_allitemcraft", "The Artisan", "Craft every station recipe.", "Building & Crafting",
            () => Math.Max(1, gd.Craftable.Count), false, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.Craftable, anySet?.ItemsCrafted, "Crafted");
            }));

        list.Add(new AchRule("ach_allweaponcraft", "The Blacksmith", "Craft every kind of weapon.", "Building & Crafting",
            () => Math.Max(1, gd.CraftableWeapons.Count), false, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.CraftableWeapons, anySet?.ItemsCrafted, "Forged");
            }));

        list.Add(new AchRule("ach_builddyrnwyn", "The Chosen One", "Assemble Dyrnwyn.", "Building & Crafting", () => 1f, true, (p, _) =>
        {
            var anySet = GetBucket(p, BucketAny);
            bool crafted = GetDictCount(anySet?.ItemsCrafted, "$item_sword_dyrnwyn") > 0f ||
                           GetDictCount(anySet?.ItemsPickedUp, "$item_sword_dyrnwyn") > 0f ||
                           (p.SaveVersion < 46 && p.Inventory.Any(i => i.PrefabName.Contains("Dyrnwyn", StringComparison.OrdinalIgnoreCase) && !i.IsCheated));
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Dyrnwyn", DisplayText = crafted ? "Dyrnwyn Assembled" : "Forge the mythical flame blade Dyrnwyn", Current = crafted ? 1f : 0f, Target = 1f, IsComplete = crafted }
            };
            return (crafted ? 1f : 0f, parts);
        }));

        // ==================== SURVIVAL & COMBAT ====================
        list.Add(new AchRule("ach_grinddays", "The Survivor", "Survive for 30 consecutive days.", "Survival & Combat", () => 30f, false, (p, _) =>
        {
            float val = Math.Max(
                GetBucketStat(p, BucketAny, "ConsecutiveDaysSurvivedMax"),
                GetBucketStat(p, BucketAny, "ConsecutiveDaysSurvived"));
            var tiers = new[] { 10, 20, 30 };
            var parts = new List<AchievementPartItem>(3);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"Day {t}", DisplayText = ok ? $"Survived {t} days" : $"Survive {t} days ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_grindeat", "No Adventuring On an Empty Stomach", "Eat 500 items of food.", "Survival & Combat", () => 500f, false, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "FoodEaten");
            var tiers = new[] { 100, 250, 500 };
            var parts = new List<AchievementPartItem>(3);
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new() { Name = $"{t} Meals", DisplayText = ok ? $"{t} meals eaten" : $"Eat {t} meals ({val:0}/{t})", Current = Math.Min(val, t), Target = t, IsComplete = ok });
            }
            return (val, parts);
        }));

        list.Add(new AchRule("ach_allfoodeaten", "The Gourmet", "Eat every kind of edible item.", "Survival & Combat",
            () => Math.Max(1, gd.FoodEaten.Count), false, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.FoodEaten, anySet?.FoodsEaten, "Eaten");
            }));

        list.Add(new AchRule("ach_grindforager", "The Forager", "Pick 250 berries and 250 mushrooms.", "Survival & Combat", () => 500f, false, (p, _) =>
        {
            float berries = Math.Min(GetBucketStat(p, BucketAny, "HarvestBerry"), 250f);
            float mushrooms = Math.Min(GetBucketStat(p, BucketAny, "HarvestMushroom"), 250f);
            float cappedTotal = berries + mushrooms;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Berries", DisplayText = berries >= 250f ? "250 Berries Picked" : $"Pick berries ({berries:0}/250)", Current = berries, Target = 250f, IsComplete = berries >= 250f },
                new() { Name = "Mushrooms", DisplayText = mushrooms >= 250f ? "250 Mushrooms Picked" : $"Pick mushrooms ({mushrooms:0}/250)", Current = mushrooms, Target = 250f, IsComplete = mushrooms >= 250f }
            };
            return (cappedTotal, parts);
        }));

        list.Add(new AchRule("ach_killallcreatures", "The Hunter", "Kill every kind of creature on any difficulty.", "Survival & Combat",
            () => Math.Max(1, gd.AllCreatures.Count), false, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.AllCreatures, anySet?.EnemyKillsTotal, "Kills");
            }));

        list.Add(new AchRule("ach_killallcreatureshard", "The Master Hunter", "Kill every kind of creature on hard difficulty.", "Survival & Combat",
            () => Math.Max(1, gd.AllCreatures.Count), false, (p, _) =>
            {
                var hardSet = GetBucket(p, BucketHard);
                return EvaluateChecklist(gd.AllCreatures, hardSet?.EnemyKillsTotal, "Hard Kills");
            }));

        list.Add(new AchRule("ach_findalltrophies", "The Trophy Collector", "Collect all trophies.", "Survival & Combat",
            () => Math.Max(1, gd.Trophies.Count), false, (p, _) =>
            {
                var anySet = GetBucket(p, BucketAny);
                return EvaluateChecklist(gd.Trophies, anySet?.ItemsPickedUp, "Picked Up");
            }));

        // ==================== MORTALITY ====================
        list.Add(new AchRule("ach_firstdeath", "The First of Many", "Meet your end, then prepare to do it all again...", "Mortality", () => 1f, true, (p, _) =>
        {
            bool ok = GetBucketStat(p, BucketAny, "Deaths") >= 1f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "First Death", DisplayText = ok ? "First Grave Planted" : "Experience mortality", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }));

        list.Add(new AchRule("ach_deathbytree", "Accidents Happen", "Get killed by a tree.", "Mortality", () => 1f, true, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "DeathByTree");
            bool ok = val > 0f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Tree Fall", DisplayText = ok ? $"Crushed by Falling Timber ({val:N0})" : "Get felled by a falling tree", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }));

        list.Add(new AchRule("ach_deathbytreeall", "That Can't Be an Accident", "Get killed by every variety of tree.", "Mortality",
            () => Math.Max(10, gd.TreeVarieties.Count), true, (p, _) =>
            {
                var missing = new List<AchievementPartItem>();
                var done = new List<AchievementPartItem>();
                foreach (var tv in gd.TreeVarieties)
                {
                    float count = GetBucketStatByIndex(p, BucketAny, tv.StatIndex);
                    bool ok = count > 0f;
                    var part = new AchievementPartItem
                    {
                        Name = tv.Name,
                        DisplayText = ok ? $"{tv.Name} (×{count:N0})" : $"{tv.Name} • {tv.Biome}",
                        Biome = tv.Biome,
                        TooltipText = $"{tv.Name} — Earliest Biome: {tv.Biome}",
                        Current = count,
                        Target = 1f,
                        IsComplete = ok
                    };
                    if (ok) done.Add(part);
                    else missing.Add(part);
                }
                var all = new List<AchievementPartItem>(missing.Count + done.Count);
                all.AddRange(missing);
                all.AddRange(done);
                return (done.Count, all);
            }));

        list.Add(new AchRule("ach_deathbyobliterator", "Obliterated", "You stood a bit too close.", "Mortality", () => 1f, true, (p, _) =>
        {
            float val = GetBucketStat(p, BucketAny, "DeathByIncinerator");
            bool ok = val > 0f;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Obliterator", DisplayText = ok ? "Vaporized by Thor's Lightning" : "Trigger lightning near Obliterator", Current = ok ? 1f : 0f, Target = 1f, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }));

        list.Add(new AchRule("ach_deathbyalltypes", "Are You Alright?", "Die in every way possible (all 16 causes).", "Mortality",
            () => Math.Max(16, gd.DeathKinds.Count), true, (p, _) =>
            {
                var missing = new List<AchievementPartItem>();
                var done = new List<AchievementPartItem>();
                foreach (var dk in gd.DeathKinds)
                {
                    float count = GetBucketStatByIndex(p, BucketAny, dk.StatIndex);
                    bool ok = count > 0f;
                    var part = new AchievementPartItem
                    {
                        Name = dk.Name,
                        DisplayText = ok ? $"{dk.Name} (×{count:N0})" : $"{dk.Name} • {dk.Biome}",
                        Biome = dk.Biome,
                        TooltipText = $"{dk.Name} — Earliest Biome: {dk.Biome}",
                        Current = count,
                        Target = 1f,
                        IsComplete = ok
                    };
                    if (ok) done.Add(part);
                    else missing.Add(part);
                }
                var all = new List<AchievementPartItem>(missing.Count + done.Count);
                all.AddRange(missing);
                all.AddRange(done);
                return (done.Count, all);
            }));

        // ==================== MILESTONE (evaluated after prerequisite rules) ====================
        list.Add(new AchRule("ach_childofodin", "Child of Odin", "Embody the spirits of the Toughest Viking, Master Hunter, Survivor and Pathfinder.", "Milestone", () => 4f, false, (_, evaluated) =>
        {
            var reqs = new (string Id, string Label)[]
            {
                ("ach_allbosseshard", "Toughest Viking"),
                ("ach_killallcreatureshard", "Master Hunter"),
                ("ach_grinddays", "Survivor"),
                ("ach_explorensewnomap", "Pathfinder")
            };
            var parts = BuildMetaParts(reqs, evaluated);
            return (parts.Count(pt => pt.IsComplete), parts);
        }));

        list.Add(new AchRule("ach_kingsqueens", "Kings and Queens of Valheim", "Embody the spirits of the Viking, Hunter, Artisan, Master Chef, Carpenter and the Explorer.", "Milestone", () => 6f, false, (_, evaluated) =>
        {
            var reqs = new (string Id, string Label)[]
            {
                ("ach_allbosses", "The Viking"),
                ("ach_killallcreatures", "The Hunter"),
                ("ach_allitemcraft", "The Artisan"),
                ("ach_allfoodcooked", "The Master Chef"),
                ("ach_allbuildpieces", "The Carpenter"),
                ("ach_explorensew", "The Explorer")
            };
            var parts = BuildMetaParts(reqs, evaluated);
            return (parts.Count(pt => pt.IsComplete), parts);
        }));

        list.Add(new AchRule("ach_everyachievement", "The Most Worthy", "Unlock every other achievement.", "Milestone", () => 50f, false, (_, evaluated) =>
        {
            int totalOther = evaluated.Count;
            int unlocked = evaluated.Values.Count(a => a.IsCompleted);
            var parts = new List<AchievementPartItem>
            {
                new()
                {
                    Name = $"{totalOther} Achievements",
                    DisplayText = $"{unlocked} / {totalOther} Achievements Unlocked",
                    Current = unlocked,
                    Target = totalOther,
                    IsComplete = totalOther > 0 && unlocked >= totalOther
                }
            };
            return (unlocked, parts);
        }));

        _rules = list;
        return list;
    }

    private static List<AchievementPartItem> BuildMetaParts(
        (string Id, string Label)[] reqs,
        Dictionary<string, AchievementItem> evaluated)
    {
        var parts = new List<AchievementPartItem>(reqs.Length);
        foreach (var (id, label) in reqs)
        {
            if (evaluated.TryGetValue(id, out var ach))
            {
                bool ok = ach.IsCompleted;
                parts.Add(new AchievementPartItem
                {
                    Name = label,
                    DisplayText = ok ? $"{label} (Unlocked)" : $"{label} ({ach.ProgressPercent}%)",
                    TooltipText = $"{ach.Title}: {ach.ProgressDisplay}",
                    Current = ach.CurrentProgress,
                    Target = ach.TargetProgress,
                    IsComplete = ok
                });
            }
            else
            {
                parts.Add(new AchievementPartItem
                {
                    Name = label,
                    DisplayText = label,
                    Current = 0f,
                    Target = 1f,
                    IsComplete = false
                });
            }
        }
        return parts;
    }

    public static void Evaluate(CharacterProfile profile)
    {
        profile.Achievements.Clear();
        var rules = GetRules();
        var evaluatedById = new Dictionary<string, AchievementItem>(rules.Count, StringComparer.OrdinalIgnoreCase);
        var sbSearch = new StringBuilder(256);

        foreach (var rule in rules)
        {
            float target = rule.GetTarget();
            if (rule.Id == "ach_everyachievement")
            {
                target = evaluatedById.Count;
            }

            var (progress, parts) = rule.Evaluate(profile, evaluatedById);
            var done = parts.Where(pt => pt.IsComplete).Select(pt => pt.Name).ToList();
            var left = parts.Where(pt => !pt.IsComplete).Select(pt => pt.Name).ToList();

            sbSearch.Clear();
            sbSearch.Append(rule.Title).Append(' ').Append(rule.Description).Append(' ').Append(rule.Category);
            for (int i = 0; i < parts.Count; i++)
            {
                sbSearch.Append(' ').Append(parts[i].Name);
                if (!string.IsNullOrEmpty(parts[i].Biome))
                {
                    sbSearch.Append(' ').Append(parts[i].Biome);
                }
            }

            var item = new AchievementItem
            {
                Id = rule.Id,
                Title = rule.Title,
                Description = rule.Description,
                Category = rule.Category,
                IsHidden = rule.IsHidden,
                CurrentProgress = progress,
                TargetProgress = target,
                Parts = parts,
                CompletedParts = done,
                RemainingParts = left,
                SearchBlob = sbSearch.ToString()
            };

            profile.Achievements.Add(item);
            evaluatedById[rule.Id] = item;
        }
    }
}
