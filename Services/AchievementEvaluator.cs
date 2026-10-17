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
        Func<CharacterProfile, (float Progress, List<string> Done, List<string> Left)> Evaluate
    );

    private static readonly List<AchRule> Rules = new()
    {
        // Meta Boss Achievement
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

            var done = new List<string>();
            var left = new List<string>();

            foreach (var b in bosses)
            {
                if (CheckBoss(p, b.Key) > 0) done.Add(b.Name);
                else left.Add(b.Name);
            }

            return (done.Count, done, left);
        }),

        // Individual Bosses
        new("ach_boss_eikthyr", "Slay Eikthyr", "Defeat the stag lord of the Meadows.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "eikthyr") > 0;
            return (ok ? 1f : 0f, ok ? new List<string> { "Eikthyr Slain" } : new(), ok ? new() : new List<string> { "Summon at Mystical Altar in Meadows" });
        }),

        new("ach_boss_elder", "Slay The Elder", "Defeat the ancient guardian of the Black Forest.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "elder") > 0 || CheckBoss(p, "theelder") > 0;
            return (ok ? 1f : 0f, ok ? new List<string> { "The Elder Slain" } : new(), ok ? new() : new List<string> { "Burn Ancient Seeds in Black Forest" });
        }),

        new("ach_boss_bonemass", "Slay Bonemass", "Defeat the lord of rotting stench in the Swamp.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "bonemass") > 0;
            return (ok ? 1f : 0f, ok ? new List<string> { "Bonemass Slain" } : new(), ok ? new() : new List<string> { "Offer Withered Bones in Swamp" });
        }),

        new("ach_boss_moder", "Slay Moder", "Defeat the sorrowful dragon queen of the Mountains.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "moder") > 0;
            return (ok ? 1f : 0f, ok ? new List<string> { "Moder Slain" } : new(), ok ? new() : new List<string> { "Offer Dragon Eggs on Mountain Peak" });
        }),

        new("ach_boss_yagluth", "Slay Yagluth", "Defeat the crowned sorcerer skeleton of the Plains.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "yagluth") > 0;
            return (ok ? 1f : 0f, ok ? new List<string> { "Yagluth Slain" } : new(), ok ? new() : new List<string> { "Offer Fuling Totems in Plains" });
        }),

        new("ach_boss_queen", "Slay The Queen", "Defeat the seeker broodmother in the Mistlands.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "queen") > 0;
            return (ok ? 1f : 0f, ok ? new List<string> { "The Queen Slain" } : new(), ok ? new() : new List<string> { "Breach the Infested Citadel in Mistlands" });
        }),

        new("ach_boss_fader", "Slay Fader", "Defeat the emerald dragon lord of the Ashlands.", "Bosses & Biomes", 1f, p =>
        {
            bool ok = CheckBoss(p, "fader") > 0 || CheckBoss(p, "ashlands") > 0;
            return (ok ? 1f : 0f, ok ? new List<string> { "Fader Slain" } : new(), ok ? new() : new List<string> { "Summon with Bell Fragments in Ashlands" });
        }),

        // Biome Exploration
        new("ach_biomes_all", "Master Explorer", "Discover all primary biomes of the Tenth Realm.", "Bosses & Biomes", 8f, p =>
        {
            var biomes = new[] { "Meadows", "BlackForest", "Swamp", "Mountain", "Plains", "Mistlands", "Ashlands", "DeepNorth" };
            var done = new List<string>();
            var left = new List<string>();

            foreach (var b in biomes)
            {
                if (p.Compendium.KnownBiomes.Any(kb => kb.Replace(" ", "").Contains(b, StringComparison.OrdinalIgnoreCase)))
                    done.Add(b);
                else
                    left.Add(b);
            }

            return (done.Count, done, left);
        }),

        // Stations
        new("ach_stations_all", "Master Craftsman", "Unlock seven essential crafting stations.", "Building & Crafting", 7f, p =>
        {
            var stations = new (string Name, string Key)[]
            {
                ("Workbench", "workbench"),
                ("Forge", "forge"),
                ("Stonecutter", "stonecutter"),
                ("Cauldron", "cauldron"),
                ("Artisan Table", "artisan"),
                ("Black Forge", "blackforge"),
                ("Galdr Table", "magetable")
            };

            var done = new List<string>();
            var left = new List<string>();

            foreach (var st in stations)
            {
                if (p.Compendium.KnownStations.Keys.Any(k => k.Contains(st.Key, StringComparison.OrdinalIgnoreCase)))
                    done.Add(st.Name);
                else
                    left.Add(st.Name);
            }

            return (done.Count, done, left);
        }),

        // Trophies
        new("ach_trophies", "Trophy Collector", "Mount 25 unique creature trophies in your hall.", "Survival & Combat", 25f, p =>
        {
            int count = p.Compendium.Trophies.Count;
            var done = p.Compendium.Trophies.Take(6).Select(t => ItemDatabase.Instance.Localize(t, t)).ToList();
            var left = count < 25 ? new List<string> { $"{25 - count} more trophies needed" } : new List<string>();
            return (count, done, left);
        }),

        // Runestones
        new("ach_runes", "Runestone Scholar", "Read and decipher 20 ancient runestones and lore tablets.", "Survival & Combat", 20f, p =>
        {
            int count = p.KnownRunestones.Count;
            var done = p.KnownRunestones.Take(4).Select(r => r.Title).ToList();
            var left = count < 20 ? new List<string> { $"{20 - count} more runestones needed" } : new List<string>();
            return (count, done, left);
        }),

        // Building
        new("ach_builder", "The Grand Architect", "Construct 1,000 structural pieces across your bases.", "Building & Crafting", 1000f, p =>
        {
            float val = GetStat(p, "BuiltPiecesNoDebt");
            var done = val >= 1000 ? new List<string> { "1,000 pieces placed" } : new List<string> { $"{val:N0} pieces placed" };
            var left = val < 1000 ? new List<string> { $"{1000 - val:N0} remaining" } : new List<string>();
            return (val, done, left);
        }),

        new("ach_comfort", "Comfort is King", "Reach a comfort level of 20 in your grand hall.", "Building & Crafting", 20f, p =>
        {
            float val = GetStat(p, "MaxComfort");
            var done = new List<string> { $"Max comfort reached: {val:N0}" };
            var left = val < 20 ? new List<string> { $"{20 - val:N0} more comfort levels needed" } : new List<string>();
            return (val, done, left);
        }),

        // Survival & Combat
        new("ach_survivor", "The Survivor", "Survive 50 consecutive in-game days without falling in battle.", "Survival & Combat", 50f, p =>
        {
            float val = GetStat(p, "ConsecutiveDaysSurvivedMax");
            var done = new List<string> { $"Max streak: {val:N0} days" };
            var left = val < 50 ? new List<string> { $"{50 - val:N0} more days to reach 50" } : new List<string>();
            return (val, done, left);
        }),

        new("ach_lonewolf", "Lone Wolf", "Vanquish a Forsaken boss single-handedly.", "Survival & Combat", 1f, p =>
        {
            float val = GetStat(p, "BossKillSolo");
            bool ok = val > 0;
            return (val, ok ? new List<string> { "Solo Boss Victory" } : new(), ok ? new() : new List<string> { "Defeat any boss alone" });
        }),

        new("ach_coop", "Stronger Together", "Vanquish a Forsaken boss alongside your clanmates.", "Survival & Combat", 1f, p =>
        {
            float val = GetStat(p, "BossKillMultiplayer");
            bool ok = val > 0;
            return (val, ok ? new List<string> { "Co-op Boss Victory" } : new(), ok ? new() : new List<string> { "Defeat any boss in multiplayer" });
        }),

        new("ach_kills", "Bane of Beasts", "Slay 1,000 enemies across the tenth realm.", "Survival & Combat", 1000f, p =>
        {
            float val = GetStat(p, "EnemyKills");
            var done = new List<string> { $"{val:N0} enemies slain" };
            var left = val < 1000 ? new List<string> { $"{1000 - val:N0} enemies remaining" } : new List<string>();
            return (val, done, left);
        }),

        // Exploration & Sailing
        new("ach_sailor", "The Sailor", "Sail a distance of 40 kilometers across the open sea.", "Exploration & Travel", 40000f, p =>
        {
            float val = GetStat(p, "DistanceSail");
            var done = new List<string> { $"Sailed: {val / 1000f:N1} km" };
            var left = val < 40000 ? new List<string> { $"{(40000 - val) / 1000f:N1} km remaining" } : new List<string>();
            return (val, done, left);
        }),

        new("ach_captain", "The Helmsman", "Steer at the helm of a ship for 20 kilometers.", "Exploration & Travel", 20000f, p =>
        {
            float val = GetStat(p, "DistanceSailHelm");
            var done = new List<string> { $"Steered: {val / 1000f:N1} km" };
            var left = val < 20000 ? new List<string> { $"{(20000 - val) / 1000f:N1} km remaining" } : new List<string>();
            return (val, done, left);
        }),

        new("ach_treasure", "Treasure Hunter", "Unearth 10 buried chests and treasures.", "Exploration & Travel", 10f, p =>
        {
            float val = GetStat(p, "TreasureBuriedFound");
            var done = new List<string> { $"{val:N0} buried chests found" };
            var left = val < 10 ? new List<string> { $"{10 - val:N0} remaining" } : new List<string>();
            return (val, done, left);
        }),

        new("ach_angler", "Master Angler", "Reel in 25 fish from rivers and oceans.", "Exploration & Travel", 25f, p =>
        {
            float val = GetStat(p, "FishCaught");
            var done = new List<string> { $"{val:N0} fish caught" };
            var left = val < 25 ? new List<string> { $"{25 - val:N0} remaining" } : new List<string>();
            return (val, done, left);
        }),

        // Mortality & Easter Eggs
        new("ach_tree_death", "Accidents Happen", "Meet your end by a falling tree.", "Mortality", 1f, p =>
        {
            float val = GetStat(p, "DeathByTree");
            bool ok = val > 0;
            return (val, ok ? new List<string> { "Crushed by a falling log" } : new(), ok ? new() : new List<string> { "Fell a tree unwisely" });
        }),

        new("ach_incinerator", "Obliterated", "Test the Thor's forge incinerator with yourself.", "Mortality", 1f, p =>
        {
            float val = GetStat(p, "DeathByIncinerator");
            bool ok = val > 0;
            return (val, ok ? new List<string> { "Incinerated by lightning" } : new(), ok ? new() : new List<string> { "Jump into an active incinerator" });
        }),

        new("ach_edge_death", "Edge of the Earth", "Sail over the edge of Yggdrasil's world.", "Mortality", 1f, p =>
        {
            float val = GetStat(p, "DeathByEdgeOfWorld");
            bool ok = val > 0;
            return (val, ok ? new List<string> { "Fell off the world edge" } : new(), ok ? new() : new List<string> { "Sail to the extreme edge of the world" });
        })
    };

    public static void Evaluate(CharacterProfile profile)
    {
        profile.Achievements.Clear();

        foreach (var rule in Rules)
        {
            var (progress, done, left) = rule.Evaluate(profile);
            profile.Achievements.Add(new AchievementItem
            {
                Id = rule.Id,
                Title = rule.Title,
                Description = rule.Description,
                Category = rule.Category,
                CurrentProgress = progress,
                TargetProgress = rule.Target,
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

    private static float CheckBoss(CharacterProfile profile, string bossKey)
    {
        if (profile.Compendium.Trophies.Any(t => t.Contains(bossKey, StringComparison.OrdinalIgnoreCase))) return 1f;
        if (profile.GuardianPower.Contains(bossKey, StringComparison.OrdinalIgnoreCase)) return 1f;

        float kills = GetStat(profile, $"SetPower{bossKey}") + GetStat(profile, $"UsePower{bossKey}");
        return kills > 0 ? 1f : 0f;
    }
}
