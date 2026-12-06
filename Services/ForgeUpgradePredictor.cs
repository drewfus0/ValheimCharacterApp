using System;
using System.Collections.Generic;
using ValheimCharacterApp.Models;

namespace ValheimCharacterApp.Services;

/// <summary>
/// Replays Valheim 1.0.30+ Forge of Potential upgrade rolls deterministically using Unity's xorshift128 PRNG
/// (matching InventoryGui.DoCrafting and Player.GetItemUpgradeChance, which seeds from PlayerProfile.m_dateCreated.GetHashCode()).
/// </summary>
public static class ForgeUpgradePredictor
{
    public const float UpgradeChance = 0.65f;
    public const float BreakChance = 1.0f;
    private const int MaxSimulatedAttempts = 64;
    private static readonly float ValueScale = BitConverter.Int32BitsToSingle(0x34000001);

    public static bool IsUpgradableAtForge(string prefabName)
    {
        if (string.IsNullOrEmpty(prefabName)) return false;
        return ValheimGameData.Instance.UpgradableItems.ContainsKey(prefabName) ||
               ValheimGameData.Instance.ForgeIdolsByPrefab.ContainsKey(prefabName);
    }

    public static (float RollValue, int NextSeed) Roll(int seed)
    {
        uint s0 = (uint)seed;
        uint s1 = s0 * 0x6C078965u + 1u;
        uint s2 = s1 * 0x6C078965u + 1u;
        uint s3 = s2 * 0x6C078965u + 1u;

        uint t0 = s0 ^ (s0 << 11);
        uint first = t0 ^ s3 ^ (t0 >> 8) ^ (s3 >> 19);

        uint t1 = s1 ^ (s1 << 11);
        uint second = t1 ^ first ^ (t1 >> 8) ^ (first >> 19);

        float val = (float)(first & 0x7FFFFFu) * ValueScale;
        int nextSeed = (int)(second % 99999999u);
        return (val, nextSeed);
    }

    public static ForgeUpgradePrediction? Predict(InventoryItem? item, CharacterProfile? profile)
    {
        if (item == null || profile == null || !IsUpgradableAtForge(item.PrefabName))
        {
            return null;
        }

        ValheimGameData.Instance.ForgeIdolsByPrefab.TryGetValue(item.PrefabName, out var idolDef);
        int inBagIdols = 0;
        if (idolDef != null)
        {
            foreach (var inv in profile.Inventory)
            {
                if (inv.PrefabName.Equals(idolDef.IdolPrefab, StringComparison.OrdinalIgnoreCase))
                {
                    inBagIdols += inv.Stack;
                }
            }
        }

        if (profile.PlayerDataVersion < 34)
        {
            return new ForgeUpgradePrediction
            {
                PrefabName = item.PrefabName,
                StartingQuality = item.Quality,
                IsSupportedSaveVersion = false,
                RequiredIdolPrefab = idolDef?.IdolPrefab ?? string.Empty,
                RequiredIdolName = idolDef?.IdolName ?? string.Empty,
                RequiredIdolAmount = idolDef?.Amount ?? 1,
                InBagIdolCount = inBagIdols
            };
        }

        var workingSeeds = new Dictionary<int, int>(profile.ItemUpgradeSeeds);
        int baseHash = ValheimHash.GetStableHashCode(item.PrefabName);
        DateTime effectiveDateCreated = profile.DateCreated == DateTime.MinValue
            ? new DateTime(2021, 2, 2)
            : profile.DateCreated;
        int dateCreatedHash = effectiveDateCreated.GetHashCode();

        int currentLevel = Math.Max(1, item.Quality);
        var steps = new List<ForgeUpgradeStep>(8);
        bool anySaved = false;
        int safeUpgrades = 0;
        int? breaksAt = null;

        for (int attempt = 0; attempt < MaxSimulatedAttempts; attempt++)
        {
            int target = currentLevel + 1;
            int key = unchecked(baseHash + target);
            bool usedSaved = workingSeeds.TryGetValue(key, out int seed);
            if (!usedSaved)
            {
                seed = unchecked(dateCreatedHash + key);
            }
            else
            {
                anySaved = true;
            }

            var (rollValue, nextSeed) = Roll(seed);
            workingSeeds[key] = nextSeed;

            if (UpgradeChance >= rollValue)
            {
                currentLevel = target;
                safeUpgrades++;
                steps.Add(new ForgeUpgradeStep
                {
                    TargetQuality = target,
                    Roll = rollValue,
                    Succeeded = true,
                    Broke = false,
                    UsedSavedSeed = usedSaved
                });
            }
            else if (BreakChance >= 1.0f - rollValue)
            {
                breaksAt = target;
                steps.Add(new ForgeUpgradeStep
                {
                    TargetQuality = target,
                    Roll = rollValue,
                    Succeeded = false,
                    Broke = true,
                    UsedSavedSeed = usedSaved
                });
                break;
            }
            else
            {
                currentLevel = Math.Max(1, target - 2);
                steps.Add(new ForgeUpgradeStep
                {
                    TargetQuality = target,
                    Roll = rollValue,
                    Succeeded = false,
                    Broke = false,
                    UsedSavedSeed = usedSaved
                });
            }
        }

        return new ForgeUpgradePrediction
        {
            PrefabName = item.PrefabName,
            StartingQuality = Math.Max(1, item.Quality),
            SafeUpgradesCount = safeUpgrades,
            BreaksAtQuality = breaksAt,
            HasAnySavedSeed = anySaved,
            IsSupportedSaveVersion = true,
            Steps = steps,
            RequiredIdolPrefab = idolDef?.IdolPrefab ?? string.Empty,
            RequiredIdolName = idolDef?.IdolName ?? string.Empty,
            RequiredIdolAmount = idolDef?.Amount ?? 1,
            InBagIdolCount = inBagIdols
        };
    }
}
