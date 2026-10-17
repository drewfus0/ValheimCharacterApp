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
        Func<CharacterProfile, (float Progress, List<AchievementPartItem> Parts)> Evaluate
    );

    private static readonly List<AchRule> Rules = new()
    {
        // 1. Meta Boss Achievement
        new("ach_boss_all", "Forsaken Slayer", "Vanquish all seven legendary Forsaken bosses of Valheim.", "Bosses & Biomes", 7f, p =>
        {
            var bosses = new (string Name, string Key)[]
            {
                ("Eikthyr", "eikthyr"),
                ("The Elder", "elder"),
                ("Bonemass", "bonemass"),
                ("Moder", "moder"),
                ("Yagluth", "yagluth"),
                ("The Queen", "queen"),
                ("Fader", "fader")
            };

            var parts = new List<AchievementPartItem>();
            foreach (var (name, key) in bosses)
            {
                bool ok = CheckBoss(p, key) > 0;
                parts.Add(new AchievementPartItem
                {
                    Name = name,
                    DisplayText = ok ? $"{name} (Slain)" : $"{name} (Alive)",
                    Current = ok ? 1 : 0,
                    Target = 1,
                    IsComplete = ok
                });
            }

            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        // 2. Master Angler (All 12 Valheim Fish Species)
        new("ach_angler", "Master Angler", "Reel in and catch every fish species across the oceans, rivers, and caves.", "Exploration & Travel", 12f, p =>
        {
            var fishSpecies = new (int Idx, string Name)[]
            {
                (1, "Perch"),
                (2, "Pike"),
                (3, "Tuna"),
                (4, "Tetra"),
                (5, "Trollfish"),
                (6, "Giant Herring"),
                (7, "Grouper"),
                (8, "Coral Cod"),
                (9, "Anglerfish"),
                (10, "Northern Salmon"),
                (11, "Magmafish"),
                (12, "Pufferfish")
            };

            var parts = new List<AchievementPartItem>();
            foreach (var (idx, name) in fishSpecies)
            {
                float caught = GetFishPickup(p, idx, name);
                bool ok = caught > 0;
                parts.Add(new AchievementPartItem
                {
                    Name = name,
                    DisplayText = ok ? $"{name} ({caught:0} caught)" : $"{name} (0 caught)",
                    Current = caught,
                    Target = 1,
                    IsComplete = ok
                });
            }

            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        // 3. Enemy Slayer / Bane of Beasts (Specific Creatures Slain)
        new("ach_kills", "Bane of Beasts", "Slay 1,000 creatures across the realm and eliminate key hostile species.", "Survival & Combat", 1000f, p =>
        {
            var enemies = new (string Key, string Name, int Target)[]
            {
                ("greydwarf", "Greydwarf", 50),
                ("greydwarfbrute", "Greydwarf Brute", 10),
                ("greydwarfshaman", "Greydwarf Shaman", 10),
                ("troll", "Troll", 5),
                ("skeleton", "Skeleton", 50),
                ("draugr", "Draugr", 25),
                ("blob", "Blob / Oozer", 10),
                ("wolf", "Wolf", 10),
                ("drake", "Drake", 5),
                ("goblin", "Fuling", 25),
                ("goblinbrute", "Fuling Berserker", 5),
                ("seeker", "Seeker", 10),
                ("seekerbrute", "Seeker Brute", 2),
                ("gjall", "Gjall", 2),
                ("dvergr", "Dvergr Rogue", 1),
                ("charred", "Charred Warrior", 10)
            };

            var parts = new List<AchievementPartItem>();
            foreach (var (key, name, target) in enemies)
            {
                float kills = GetEnemyKills(p, key);
                bool ok = kills >= target;
                parts.Add(new AchievementPartItem
                {
                    Name = name,
                    DisplayText = ok ? $"{name}: {kills:N0}/{target} slain" : $"{name}: {kills:N0}/{target} slain",
                    Current = kills,
                    Target = target,
                    IsComplete = ok
                });
            }

            float totalKills = GetStat(p, "EnemyKills");
            return (totalKills, parts);
        }),

        // 4. Mortality / Ways to Die (Death Causes Breakdown)
        new("ach_deaths_all", "A Thousand Ways to Die", "Experience the tragic, unusual, and heroic ways a Viking can meet Odin.", "Mortality", 13f, p =>
        {
            var deaths = new (string Stat, string Name)[]
            {
                ("DeathByTree", "Falling Tree"),
                ("DeathByFall", "Fall from Height"),
                ("DeathByDrowning", "Drowning at Sea"),
                ("DeathByFreezing", "Freezing Cold"),
                ("DeathByBurning", "Engulfed in Fire"),
                ("DeathByPoisoned", "Lethal Poison"),
                ("DeathBySmoke", "Smoke Inhalation"),
                ("DeathByEdgeOfWorld", "Edge of the World"),
                ("DeathByIncinerator", "Thor's Incinerator"),
                ("DeathByStalagtite", "Falling Stalactite"),
                ("DeathByImpact", "Cart / Physical Impact"),
                ("DeathByTurret", "Ballista Turret"),
                ("DeathByAshlandsLava", "Ashlands Lava")
            };

            var parts = new List<AchievementPartItem>();
            foreach (var (stat, name) in deaths)
            {
                float count = GetStat(p, stat);
                bool ok = count > 0;
                parts.Add(new AchievementPartItem
                {
                    Name = name,
                    DisplayText = ok ? $"{name} ({count:0} deaths)" : $"{name} (0 deaths)",
                    Current = count,
                    Target = 1,
                    IsComplete = ok
                });
            }

            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        // 5. Biome Exploration
        new("ach_biomes_all", "Master Explorer", "Discover all eight primary biomes of the Tenth Realm.", "Bosses & Biomes", 8f, p =>
        {
            var biomes = new[] { "Meadows", "BlackForest", "Swamp", "Mountain", "Plains", "Mistlands", "Ashlands", "DeepNorth" };
            var parts = new List<AchievementPartItem>();

            foreach (var b in biomes)
            {
                bool ok = p.Compendium.KnownBiomes.Any(kb => kb.Replace(" ", "").Contains(b, StringComparison.OrdinalIgnoreCase));
                string displayName = b switch
                {
                    "BlackForest" => "Black Forest",
                    "DeepNorth" => "Deep North",
                    _ => b
                };

                parts.Add(new AchievementPartItem
                {
                    Name = displayName,
                    DisplayText = ok ? $"{displayName} (Discovered)" : $"{displayName} (Undiscovered)",
                    Current = ok ? 1 : 0,
                    Target = 1,
                    IsComplete = ok
                });
            }

            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        // 6. Crafting Stations
        new("ach_stations_all", "Master Craftsman", "Unlock seven essential crafting stations across technological tiers.", "Building & Crafting", 7f, p =>
        {
            var stations = new (string Name, string Key)[]
            {
                ("Workbench", "workbench"),
                ("Forge", "forge"),
                ("Cauldron", "cauldron"),
                ("Stonecutter", "stonecutter"),
                ("Artisan Table", "artisan"),
                ("Black Forge", "blackforge"),
                ("Galdr Table", "magetable")
            };

            var parts = new List<AchievementPartItem>();
            foreach (var (name, key) in stations)
            {
                int lvl = 0;
                var found = p.UnlockedStations.FirstOrDefault(st => st.RawKey.Contains(key, StringComparison.OrdinalIgnoreCase));
                if (found != null) lvl = found.Level;
                else if (p.Compendium.KnownStations.TryGetValue(key, out int l)) lvl = l;

                bool ok = lvl > 0;
                parts.Add(new AchievementPartItem
                {
                    Name = name,
                    DisplayText = ok ? $"{name} (Lvl {lvl})" : $"{name} (Locked)",
                    Current = lvl,
                    Target = 1,
                    IsComplete = ok
                });
            }

            return (parts.Count(pt => pt.IsComplete), parts);
        }),

        // 7. Individual Bosses
        new("ach_boss_eikthyr", "Slay Eikthyr", "Defeat the stag lord of the Meadows.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "eikthyr") > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Eikthyr", DisplayText = ok ? "Eikthyr Defeated" : "Summon at Mystical Altar with Deer Trophies", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_boss_elder", "Slay The Elder", "Defeat the ancient guardian of the Black Forest.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "elder") > 0 || CheckBoss(p, "theelder") > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "The Elder", DisplayText = ok ? "The Elder Defeated" : "Burn 3 Ancient Seeds in Black Forest", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_boss_bonemass", "Slay Bonemass", "Defeat the lord of rotting stench in the Swamp.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "bonemass") > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Bonemass", DisplayText = ok ? "Bonemass Defeated" : "Offer 10 Withered Bones in the Swamp", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_boss_moder", "Slay Moder", "Defeat the sorrowful dragon queen of the Mountains.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "moder") > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Moder", DisplayText = ok ? "Moder Defeated" : "Offer 3 Dragon Eggs on Mountain Peak", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_boss_yagluth", "Slay Yagluth", "Defeat the crowned sorcerer skeleton of the Plains.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "yagluth") > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Yagluth", DisplayText = ok ? "Yagluth Defeated" : "Offer 5 Fuling Totems on Plains Altar", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_boss_queen", "Slay The Queen", "Defeat the seeker broodmother in the Mistlands.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "queen") > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "The Queen", DisplayText = ok ? "The Queen Defeated" : "Forge Sealbreaker to breach Infested Citadel", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        new("ach_boss_fader", "Slay Fader", "Defeat the emerald dragon lord of the Ashlands.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "fader") > 0 || CheckBoss(p, "ashlands") > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Fader", DisplayText = ok ? "Fader Defeated" : "Offer 3 Bell Fragments in Ashlands", Current = ok ? 1 : 0, Target = 1, IsComplete = ok }
            };
            return (ok ? 1f : 0f, parts);
        }),

        // 8. Trophies
        new("ach_trophies", "Trophy Collector", "Mount 25 unique creature trophies in your hall.", "Survival & Combat", 25f, p =>
        {
            int count = p.Compendium.Trophies.Count;
            var parts = new List<AchievementPartItem>();
            foreach (var t in p.Compendium.Trophies.Take(8))
            {
                string loc = ItemDatabase.Instance.Localize(t, t);
                parts.Add(new AchievementPartItem { Name = loc, DisplayText = loc, Current = 1, Target = 1, IsComplete = true });
            }
            if (count < 25)
            {
                parts.Add(new AchievementPartItem { Name = "Missing", DisplayText = $"{25 - count} more unique trophies needed", Current = count, Target = 25, IsComplete = false });
            }
            return (count, parts);
        }),

        // 9. Runestones
        new("ach_runes", "Runestone Scholar", "Read and decipher 20 ancient runestones and lore tablets.", "Survival & Combat", 20f, p =>
        {
            int count = p.KnownRunestones.Count;
            var parts = new List<AchievementPartItem>();
            foreach (var r in p.KnownRunestones.Take(6))
            {
                parts.Add(new AchievementPartItem { Name = r.Title, DisplayText = r.Title, Current = 1, Target = 1, IsComplete = true });
            }
            if (count < 20)
            {
                parts.Add(new AchievementPartItem { Name = "Remaining", DisplayText = $"{20 - count} more runestones needed", Current = count, Target = 20, IsComplete = false });
            }
            return (count, parts);
        }),

        // 10. Building
        new("ach_builder", "The Grand Architect", "Construct 1,000 structural pieces across your bases.", "Building & Crafting", 1000f, p =>
        {
            float val = GetStat(p, "BuiltPiecesNoDebt");
            var tiers = new[] { 250, 500, 750, 1000 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new AchievementPartItem
                {
                    Name = $"{t} Pieces",
                    DisplayText = ok ? $"Tier {t:N0} pieces built" : $"Reach {t:N0} pieces ({val:N0}/{t})",
                    Current = Math.Min(val, t),
                    Target = t,
                    IsComplete = ok
                });
            }
            return (val, parts);
        }),

        new("ach_comfort", "Comfort is King", "Reach a comfort level of 20 in your grand hall.", "Building & Crafting", 20f, p =>
        {
            float val = GetStat(p, "MaxComfort");
            var tiers = new[] { 5, 10, 15, 20 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new AchievementPartItem
                {
                    Name = $"Comfort {t}",
                    DisplayText = ok ? $"Comfort {t} achieved" : $"Comfort {t} ({val:N0}/{t})",
                    Current = Math.Min(val, t),
                    Target = t,
                    IsComplete = ok
                });
            }
            return (val, parts);
        }),

        // 11. Survivor
        new("ach_survivor", "The Survivor", "Survive 50 consecutive in-game days without falling in battle.", "Survival & Combat", 50f, p =>
        {
            float val = GetStat(p, "ConsecutiveDaysSurvivedMax");
            var tiers = new[] { 10, 25, 50 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new AchievementPartItem
                {
                    Name = $"Day {t}",
                    DisplayText = ok ? $"Survived {t} days" : $"Survive {t} days ({val:N0}/{t})",
                    Current = Math.Min(val, t),
                    Target = t,
                    IsComplete = ok
                });
            }
            return (val, parts);
        }),

        // 12. Boss Solo & Co-op
        new("ach_lonewolf", "Lone Wolf", "Vanquish a Forsaken boss single-handedly.", "Survival & Combat", 1f, p =>
        {
            float val = GetStat(p, "BossKillSolo");
            bool ok = val > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Solo Boss Kill", DisplayText = ok ? "Solo Boss Victory Achieved" : "Defeat any boss alone", Current = val, Target = 1, IsComplete = ok }
            };
            return (val, parts);
        }),

        new("ach_coop", "Stronger Together", "Vanquish a Forsaken boss alongside your clanmates.", "Survival & Combat", 1f, p =>
        {
            float val = GetStat(p, "BossKillMultiplayer");
            bool ok = val > 0;
            var parts = new List<AchievementPartItem>
            {
                new() { Name = "Co-op Boss Kill", DisplayText = ok ? "Multiplayer Boss Victory Achieved" : "Defeat any boss in multiplayer", Current = val, Target = 1, IsComplete = ok }
            };
            return (val, parts);
        }),

        // 13. Sailing
        new("ach_sailor", "The Sailor", "Sail a distance of 40 kilometers across the open sea.", "Exploration & Travel", 40000f, p =>
        {
            float val = GetStat(p, "DistanceSail");
            var tiers = new[] { 10000f, 20000f, 30000f, 40000f };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new AchievementPartItem
                {
                    Name = $"{t / 1000f:0} km",
                    DisplayText = ok ? $"Sailed {t / 1000f:0} km" : $"Sail {t / 1000f:0} km ({val / 1000f:0.1}/{t / 1000f:0} km)",
                    Current = Math.Min(val, t),
                    Target = t,
                    IsComplete = ok
                });
            }
            return (val, parts);
        }),

        // 14. Treasure Hunter
        new("ach_treasure", "Treasure Hunter", "Unearth 10 buried chests and treasures.", "Exploration & Travel", 10f, p =>
        {
            float val = GetStat(p, "TreasureBuriedFound");
            var tiers = new[] { 2, 5, 10 };
            var parts = new List<AchievementPartItem>();
            foreach (var t in tiers)
            {
                bool ok = val >= t;
                parts.Add(new AchievementPartItem
                {
                    Name = $"{t} Chests",
                    DisplayText = ok ? $"{t} buried chests found" : $"Find {t} buried chests ({val:0}/{t})",
                    Current = Math.Min(val, t),
                    Target = t,
                    IsComplete = ok
                });
            }
            return (val, parts);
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
            // Fallback to stats
            float statKill = GetStat(profile, enemyKey);
            if (statKill > 0) maxKills = statKill;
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

        // Also check if in inventory or discovered unique items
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
