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
        Func<CharacterProfile, float> GetProgress
    );

    private static readonly List<AchRule> Rules = new()
    {
        new("ach_arrived", "I Have Arrived!", "Spawn into the realm of Valheim for the first time.", "General", 1f,
            p => GetStat(p, "PlayerSpawn")),

        new("ach_builder", "The Builder", "Construct 500 pieces without using free-build mode.", "Building", 500f,
            p => GetStat(p, "BuiltPiecesNoDebt")),

        new("ach_hall", "Mighty Halls", "Reach a building height of 20 meters.", "Building", 20f,
            p => GetStat(p, "MaxBuildingHeight")),

        new("ach_mountain", "Top of the World", "Construct a piece at an altitude of 100 meters.", "Building", 100f,
            p => GetStat(p, "MaxBuildingHeightWorld")),

        new("ach_comfort", "Comfort is King", "Reach a comfort level of 20 in your home.", "Building", 20f,
            p => GetStat(p, "MaxComfort")),

        new("ach_architect", "The Architect", "Expand a base into a thriving settlement.", "Building", 1f,
            p => GetStat(p, "VillagePointsMax")),

        new("ach_lumberjack", "The Lumberjack", "Fell 500 trees in the wild.", "Harvesting", 500f,
            p => GetStat(p, "Tree")),

        new("ach_farmer", "The Farmer", "Harvest 500 cultivated crops.", "Harvesting", 500f,
            p => GetStat(p, "HarvestCrop")),

        new("ach_forager", "The Forager", "Forage 250 berries and 250 wild mushrooms.", "Harvesting", 500f,
            p => GetStat(p, "HarvestBerry") + GetStat(p, "HarvestMushroom")),

        new("ach_beekeeper", "The Beekeeper", "Harvest honey from beehives 500 times.", "Harvesting", 500f,
            p => GetStat(p, "BeesHarvested")),

        new("ach_cook", "The Cook", "Prepare or craft 100 meals.", "Cooking", 100f,
            p => GetStat(p, "CraftFood")),

        new("ach_food_eaten", "Full Belly Viking", "Consume 500 items of nourishing food.", "Cooking", 500f,
            p => GetStat(p, "FoodEaten")),

        new("ach_survivor", "The Survivor", "Survive 30 consecutive in-game days without falling in battle.", "Survival", 30f,
            p => GetStat(p, "ConsecutiveDaysSurvivedMax")),

        new("ach_sailor", "The Sailor", "Sail a distance of 40 kilometers across the open sea.", "Exploration", 40000f,
            p => GetStat(p, "DistanceSail")),

        new("ach_captain", "The Captain", "Steer at the helm of a ship for 20 kilometers.", "Exploration", 20000f,
            p => GetStat(p, "DistanceSailHelm")),

        new("ach_treasure", "The Treasure Hunter", "Unearth 10 buried chests and treasures.", "Exploration", 10f,
            p => GetStat(p, "TreasureBuriedFound")),

        new("ach_leviathan", "No Time For Snoozing", "Mine chitin from a Leviathan before it submerges.", "Exploration", 1f,
            p => GetStat(p, "LeviathanSink")),

        new("ach_lonewolf", "Lone Wolf", "Vanquish any Forsaken boss single-handedly.", "Combat", 1f,
            p => GetStat(p, "BossKillSolo")),

        new("ach_coop", "Stronger Together", "Vanquish a Forsaken boss alongside your clan.", "Combat", 1f,
            p => GetStat(p, "BossKillMultiplayer")),

        new("ach_boss_eikthyr", "Defeat Eikthyr", "Slay Eikthyr, the stag lord of the Meadows.", "Bosses", 1f,
            p => CheckBoss(p, "eikthyr")),

        new("ach_boss_elder", "Defeat The Elder", "Slay The Elder, ancient guardian of the Black Forest.", "Bosses", 1f,
            p => CheckBoss(p, "theelder") + CheckBoss(p, "elder")),

        new("ach_boss_bonemass", "Defeat Bonemass", "Slay Bonemass, lord of rotting stench in the Swamp.", "Bosses", 1f,
            p => CheckBoss(p, "bonemass")),

        new("ach_boss_moder", "Defeat Moder", "Slay Moder, the sorrowful dragon queen of the Mountains.", "Bosses", 1f,
            p => CheckBoss(p, "moder")),

        new("ach_boss_yagluth", "Defeat Yagluth", "Slay Yagluth, the crowned sorcerer of the Plains.", "Bosses", 1f,
            p => CheckBoss(p, "yagluth")),

        new("ach_boss_queen", "Defeat The Queen", "Slay The Queen, broodmother of the Mistlands.", "Bosses", 1f,
            p => CheckBoss(p, "queen")),

        new("ach_angler", "The Master Angler", "Reel in 20 fish from rivers and oceans.", "Gathering", 20f,
            p => GetStat(p, "FishCaught")),

        new("ach_tree_death", "Accidents Happen", "Meet your end by a felling tree.", "Mortality", 1f,
            p => GetStat(p, "DeathByTree")),

        new("ach_incinerator", "Obliterated", "Discover the danger of jumping into an active incinerator.", "Mortality", 1f,
            p => GetStat(p, "DeathByIncinerator")),

        new("ach_edge_death", "The Legends Are True", "Sail or fall over the edge of Yggdrasil's world.", "Mortality", 1f,
            p => GetStat(p, "DeathByEdgeOfWorld"))
    };

    public static void Evaluate(CharacterProfile profile)
    {
        profile.Achievements.Clear();

        foreach (var rule in Rules)
        {
            float current = rule.GetProgress(profile);
            profile.Achievements.Add(new AchievementItem
            {
                Id = rule.Id,
                Title = rule.Title,
                Description = rule.Description,
                Category = rule.Category,
                CurrentProgress = current,
                TargetProgress = rule.Target
            });
        }
    }

    private static float GetStat(CharacterProfile profile, string statName)
    {
        // Check Default / Normal stats first (Difficulty 4 or 0)
        var stat = profile.Stats.FirstOrDefault(s => (s.DifficultyIndex == 4 || s.DifficultyIndex == 0) &&
                                                    s.Name.Replace(" ", "").Equals(statName, StringComparison.OrdinalIgnoreCase));
        if (stat != null) return stat.RawValue;

        // Fallback: search all stats
        var anyStat = profile.Stats.FirstOrDefault(s => s.Name.Replace(" ", "").Equals(statName, StringComparison.OrdinalIgnoreCase));
        return anyStat?.RawValue ?? 0f;
    }

    private static float CheckBoss(CharacterProfile profile, string bossName)
    {
        // Check trophies in compendium
        if (profile.Compendium.Trophies.Any(t => t.Contains(bossName, StringComparison.OrdinalIgnoreCase))) return 1f;

        // Check guardian powers
        if (profile.GuardianPower.Contains(bossName, StringComparison.OrdinalIgnoreCase)) return 1f;

        // Check stats
        float kills = GetStat(profile, $"SetPower{bossName}") + GetStat(profile, $"UsePower{bossName}");
        return kills > 0 ? 1f : 0f;
    }
}
