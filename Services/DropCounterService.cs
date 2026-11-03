using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ValheimCharacterApp.Models;

namespace ValheimCharacterApp.Services;

public static class DropCounterService
{
    public const float PityLimit = 0.3f;

    private sealed record PrecomputedDropRow(
        string CreaturePrefab,
        string CreatureName,
        int Stars,
        int MaxStars,
        string Biome,
        int BiomeOrder,
        string ItemPrefab,
        string ItemName,
        string Category,
        float FinalChance,
        bool ScalesWithStars,
        int CounterKey,
        int FirstDropWithin,
        int LongestGap
    );

    private static readonly Lazy<PrecomputedTable> _table = new(BuildPrecomputedTable);

    private sealed record PrecomputedTable(
        List<PrecomputedDropRow> Rows,
        HashSet<int> KnownCounterKeys,
        HashSet<int> PrimaryRowIndices,
        Dictionary<int, (string Summary, string Tooltip, string AllSharedNames)> SharedInfoByRowIndex
    );

    public static float ComputeFinalChance(float baseChance, bool scalesWithStars, int stars)
    {
        return baseChance * (scalesWithStars ? (1 << stars) : 1);
    }

    public static int? ComputeCounterKey(string itemPrefab, float finalChance)
    {
        if (!(finalChance > 0f && finalChance <= PityLimit))
        {
            return null;
        }

        // Mono evaluates (int)(chance * 1000) in double precision on the 32-bit float chance:
        // e.g. 0.03f -> 0.029999999329447746 * 1000.0 -> 29 (not 30).
        int chancePart = (int)((double)finalChance * 1000.0);
        return unchecked(ValheimHash.GetStableHashCode(itemPrefab) + chancePart);
    }

    public static int ComputeFirstDropWithin(float finalChance)
    {
        return (int)(1.0 / (double)finalChance * 2.0);
    }

    public static string CategorizeDropItem(string itemPrefab)
    {
        if (itemPrefab.StartsWith("Trophy", StringComparison.OrdinalIgnoreCase))
            return "Trophies";
        if (itemPrefab.StartsWith("Mold", StringComparison.OrdinalIgnoreCase) ||
            itemPrefab.EndsWith("Key", StringComparison.OrdinalIgnoreCase))
            return "Moulds & Keys";
        if (itemPrefab.Contains("Gemstone", StringComparison.OrdinalIgnoreCase) ||
            itemPrefab.Equals("Coins", StringComparison.OrdinalIgnoreCase) ||
            itemPrefab.Equals("GoblinTotem", StringComparison.OrdinalIgnoreCase) ||
            itemPrefab.Equals("MemorialCoal", StringComparison.OrdinalIgnoreCase))
            return "Gems & Treasure";
        return "Materials & Food";
    }

    // Priority order matching ValheimSaveParser's drop_counters.py canonical counter representative
    private static int GetCreatureCanonicalRank(string creaturePrefab) => creaturePrefab switch
    {
        "Greydwarf" or "Skeleton" or "Draugr" or "Draugr_Elite"
        or "Ghost" or "Leech" or "Hatchling" or "Goblin" or "GoblinBrute"
        or "Dverger" or "Morgen" or "Bjorn" or "Blob" or "JotunWarrior" => 0,
        "Draugr_Ranged" or "GoblinArcher" => 1,
        _ when creaturePrefab.Contains("sleeping", StringComparison.OrdinalIgnoreCase) => 3,
        _ => 2
    };

    private static PrecomputedTable BuildPrecomputedTable()
    {
        var gd = ValheimGameData.Instance;
        var rows = new List<PrecomputedDropRow>(256);
        var byKey = new Dictionary<int, List<int>>();

        foreach (var creature in gd.CreatureDrops)
        {
            int biomeOrder = gd.GetBiomeRank(creature.Biome);

            foreach (var drop in creature.Drops)
            {
                string itemName = gd.DropItemNames.TryGetValue(drop.ItemPrefab, out var locName) && !string.IsNullOrWhiteSpace(locName)
                    ? locName
                    : ItemDatabase.Instance.GetItemByPrefab(drop.ItemPrefab).Name;

                string category = CategorizeDropItem(drop.ItemPrefab);

                for (int stars = 0; stars <= creature.MaxStars; stars++)
                {
                    float finalChance = ComputeFinalChance(drop.BaseChance, drop.ScalesWithStars, stars);
                    int? key = ComputeCounterKey(drop.ItemPrefab, finalChance);
                    if (!key.HasValue) continue;

                    int firstDrop = ComputeFirstDropWithin(finalChance);
                    int rowIdx = rows.Count;

                    rows.Add(new PrecomputedDropRow(
                        CreaturePrefab: creature.Prefab,
                        CreatureName: creature.DisplayName,
                        Stars: stars,
                        MaxStars: creature.MaxStars,
                        Biome: creature.Biome,
                        BiomeOrder: biomeOrder,
                        ItemPrefab: drop.ItemPrefab,
                        ItemName: itemName,
                        Category: category,
                        FinalChance: finalChance,
                        ScalesWithStars: drop.ScalesWithStars,
                        CounterKey: key.Value,
                        FirstDropWithin: firstDrop,
                        LongestGap: firstDrop + 1
                    ));

                    if (!byKey.TryGetValue(key.Value, out var list))
                    {
                        list = new List<int>(4);
                        byKey[key.Value] = list;
                    }
                    list.Add(rowIdx);
                }
            }
        }

        var primaryIndices = new HashSet<int>();
        var sharedByRow = new Dictionary<int, (string Summary, string Tooltip, string AllSharedNames)>();

        foreach (var kvp in byKey)
        {
            var indices = kvp.Value;
            // Pick canonical primary row for this CounterKey
            int bestIdx = indices
                .OrderBy(idx => GetCreatureCanonicalRank(rows[idx].CreaturePrefab))
                .ThenBy(idx => rows[idx].Stars)
                .ThenBy(idx => rows[idx].CreatureName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(idx => rows[idx].CreaturePrefab, StringComparer.OrdinalIgnoreCase)
                .First();
            primaryIndices.Add(bestIdx);

            if (indices.Count > 1)
            {
                for (int i = 0; i < indices.Count; i++)
                {
                    int selfIdx = indices[i];
                    var selfRow = rows[selfIdx];
                    var peers = indices.Where(other => other != selfIdx).Select(other => rows[other]).ToList();

                    // Compact peer notation: collapse all star levels of another creature into Creature.* when complete
                    var byPeerCreature = peers.GroupBy(p => p.CreaturePrefab, StringComparer.OrdinalIgnoreCase).ToList();
                    var shortLabels = new List<string>(byPeerCreature.Count);
                    var fullLines = new List<string>(peers.Count);
                    var searchNames = new StringBuilder();

                    foreach (var grp in byPeerCreature)
                    {
                        var sample = grp.First();
                        searchNames.Append(' ').Append(sample.CreaturePrefab).Append(' ').Append(sample.CreatureName);

                        if (sample.CreaturePrefab != selfRow.CreaturePrefab &&
                            sample.MaxStars > 0 &&
                            grp.Count() == sample.MaxStars + 1)
                        {
                            shortLabels.Add($"{sample.CreatureName} (0–{sample.MaxStars}★)");
                        }
                        else
                        {
                            foreach (var p in grp.OrderBy(x => x.Stars))
                            {
                                string starTag = p.Stars == 0 ? "0★" : $"{p.Stars}★";
                                shortLabels.Add(p.CreaturePrefab == selfRow.CreaturePrefab
                                    ? $"{starTag} {p.CreatureName}"
                                    : $"{p.CreatureName} ({starTag})");
                            }
                        }

                        foreach (var p in grp.OrderBy(x => x.Stars))
                        {
                            fullLines.Add($"• {p.CreatureName} [{p.CreaturePrefab}.{p.Stars}]");
                        }
                    }

                    string summary = shortLabels.Count <= 3
                        ? string.Join(", ", shortLabels)
                        : $"{string.Join(", ", shortLabels.Take(3))} +{shortLabels.Count - 3} more";

                    string tooltip = "Shares the exact same drop counter with:\n" + string.Join("\n", fullLines);
                    sharedByRow[selfIdx] = (summary, tooltip, searchNames.ToString());
                }
            }
        }

        return new PrecomputedTable(rows, byKey.Keys.ToHashSet(), primaryIndices, sharedByRow);
    }

    public static void PopulateDropCounters(CharacterProfile profile)
    {
        var table = _table.Value;
        profile.DropCounters.Clear();

        var saved = profile.PseudoDropCounters;
        var nextKillKeys = new HashSet<int>();

        for (int i = 0; i < table.Rows.Count; i++)
        {
            var r = table.Rows[i];
            bool started = saved.TryGetValue(r.CounterKey, out int rawCounter);
            bool isPrimary = table.PrimaryRowIndices.Contains(i);

            table.SharedInfoByRowIndex.TryGetValue(i, out var shared);

            int killsLeft = started ? Math.Max(rawCounter, 1) : r.FirstDropWithin;
            if (started && killsLeft == 1)
            {
                nextKillKeys.Add(r.CounterKey);
            }

            var sbTip = new StringBuilder(256);
            sbTip.AppendLine($"{r.ItemName} ({r.ItemPrefab})");
            sbTip.AppendLine($"Creature: {r.CreatureName} ({r.CreaturePrefab}, {r.Stars}★ / max {r.MaxStars}★) • Biome: {r.Biome}");
            sbTip.AppendLine($"Drop Chance: {r.FinalChance * 100f:0.##}% ({(r.ScalesWithStars && r.MaxStars > 0 ? "doubles per star" : "does not scale with stars")})");
            sbTip.AppendLine($"First Drop Guarantee: within {r.FirstDropWithin} kills • Longest Gap Between Drops: {r.LongestGap} kills");
            if (started)
            {
                sbTip.AppendLine(killsLeft == 1
                    ? $"Current Status: GUARANTEED ON NEXT KILL! (saved counter = {rawCounter})"
                    : $"Current Status: Drops in {killsLeft} kills (saved counter = {rawCounter})");
            }
            else
            {
                sbTip.AppendLine($"Current Status: Not started yet (first drop arrives within {r.FirstDropWithin} kills)");
            }

            if (!string.IsNullOrEmpty(shared.Tooltip))
            {
                sbTip.AppendLine().Append(shared.Tooltip);
            }

            string searchBlob = $"{r.ItemName} {r.ItemPrefab} {r.CreatureName} {r.CreaturePrefab} {r.Biome} {r.Category} {r.CreaturePrefab}.{r.Stars}.{r.ItemPrefab}{shared.AllSharedNames}";

            var individualTier = new DropCounterTierItem
            {
                Stars = r.Stars,
                FinalChance = r.FinalChance,
                FirstDropWithin = r.FirstDropWithin,
                LongestGap = r.LongestGap,
                CounterKey = r.CounterKey,
                IsPrimaryForCounterKey = isPrimary,
                IsStarted = started,
                SavedCounterValue = rawCounter
            };

            profile.DropCounters.Add(new DropCounterItem
            {
                CreaturePrefab = r.CreaturePrefab,
                CreatureName = r.CreatureName,
                Stars = r.Stars,
                MaxStars = r.MaxStars,
                Biome = r.Biome,
                BiomeOrder = r.BiomeOrder,
                ItemPrefab = r.ItemPrefab,
                ItemName = r.ItemName,
                Category = r.Category,
                FinalChance = r.FinalChance,
                ScalesWithStars = r.ScalesWithStars,
                CounterKey = r.CounterKey,
                IsPrimaryForCounterKey = isPrimary,
                FirstDropWithin = r.FirstDropWithin,
                LongestGap = r.LongestGap,
                IsStarted = started,
                SavedCounterValue = rawCounter,
                SharedWithSummary = shared.Summary ?? string.Empty,
                SharedWithTooltip = shared.Tooltip ?? string.Empty,
                SearchText = searchBlob,
                FullTooltip = sbTip.ToString().TrimEnd(),
                Tiers = new[] { individualTier }
            });
        }

        profile.GroupedDropCounters.Clear();
        var byGroup = profile.DropCounters
            .GroupBy(d => (d.CreaturePrefab, d.ItemPrefab))
            .ToList();

        foreach (var grp in byGroup)
        {
            var tierList = grp.OrderBy(t => t.Stars).Select(d => new DropCounterTierItem
            {
                Stars = d.Stars,
                FinalChance = d.FinalChance,
                FirstDropWithin = d.FirstDropWithin,
                LongestGap = d.LongestGap,
                CounterKey = d.CounterKey,
                IsPrimaryForCounterKey = d.IsPrimaryForCounterKey,
                IsStarted = d.IsStarted,
                SavedCounterValue = d.SavedCounterValue
            }).ToList();

            var primary = grp.OrderBy(t => t.Stars).First();

            var sbTip = new StringBuilder(256);
            sbTip.AppendLine($"{primary.ItemName} ({primary.ItemPrefab})");
            sbTip.AppendLine($"Creature: {primary.CreatureName} ({primary.CreaturePrefab}, max {primary.MaxStars}★) • Biome: {primary.Biome}");
            sbTip.AppendLine($"Category: {primary.Category} • Scaling: {(primary.ScalesWithStars && primary.MaxStars > 0 ? "doubles per star" : "fixed rate")}");
            sbTip.AppendLine();
            sbTip.AppendLine("Star Level Tiers & Drop Counters:");
            foreach (var t in tierList)
            {
                string status = !t.IsStarted
                    ? $"Not started (guaranteed within {t.FirstDropWithin} kills)"
                    : (t.IsNextKillGuaranteed
                        ? "⚡ GUARANTEED ON NEXT KILL!"
                        : $"Drops in {t.KillsRemaining} kills (saved counter = {t.SavedCounterValue})");
                sbTip.AppendLine($" • [{t.StarDisplay}] {t.ChanceDisplay} chance: {status}");
            }

            if (!string.IsNullOrEmpty(primary.SharedWithTooltip))
            {
                sbTip.AppendLine().Append(primary.SharedWithTooltip);
            }

            string combinedSearch = string.Join(" ", grp.Select(d => d.SearchText).Distinct());

            profile.GroupedDropCounters.Add(new DropCounterItem
            {
                CreaturePrefab = primary.CreaturePrefab,
                CreatureName = primary.CreatureName,
                Stars = primary.Stars,
                MaxStars = primary.MaxStars,
                Biome = primary.Biome,
                BiomeOrder = primary.BiomeOrder,
                ItemPrefab = primary.ItemPrefab,
                ItemName = primary.ItemName,
                Category = primary.Category,
                FinalChance = primary.FinalChance,
                ScalesWithStars = primary.ScalesWithStars,
                CounterKey = primary.CounterKey,
                IsPrimaryForCounterKey = tierList.Any(t => t.IsPrimaryForCounterKey),
                FirstDropWithin = primary.FirstDropWithin,
                LongestGap = primary.LongestGap,
                IsStarted = tierList.Any(t => t.IsStarted),
                SavedCounterValue = primary.SavedCounterValue,
                SharedWithSummary = primary.SharedWithSummary,
                SharedWithTooltip = primary.SharedWithTooltip,
                SearchText = combinedSearch,
                FullTooltip = sbTip.ToString().TrimEnd(),
                Tiers = tierList
            });
        }

        profile.GuaranteedNextKillDropsCount = nextKillKeys.Count;
        profile.UnknownDropCountersCount = saved.Keys.Count(k => !table.KnownCounterKeys.Contains(k));
    }

    /// <summary>
    /// Supports both natural multi-word search AND ValheimSaveParser's dot-filter notation:
    /// e.g. "trophy", "greyd.troph", "Greydwarf.1.TrophyGreydwarf", "Wolf.1", ".coins", "Mold*Legs".
    /// </summary>
    public static bool MatchesQuery(DropCounterItem item, string rawQuery)
    {
        if (string.IsNullOrWhiteSpace(rawQuery)) return true;
        string q = rawQuery.Trim();

        // Dot-notation filter: creature.item, creature.N.item, creature.N, .item
        if (q.Contains('.'))
        {
            if (TryMatchDotFilter(item, q, out bool dotMatched))
            {
                return dotMatched;
            }
        }

        // Wildcard pattern without dots (e.g., Mold*Legs)
        if (q.Contains('*'))
        {
            return WildcardContains(item.ItemPrefab, q) ||
                   WildcardContains(item.ItemName, q) ||
                   WildcardContains(item.CreaturePrefab, q) ||
                   WildcardContains(item.CreatureName, q);
        }

        // Multi-word natural text search across item, creature, biome, category, and shared peers
        if (q.Contains(' '))
        {
            var tokens = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                if (!item.SearchText.Contains(tokens[i], StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            return true;
        }

        return item.SearchText.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryMatchDotFilter(DropCounterItem item, string filter, out bool matched)
    {
        matched = false;
        string normalized = Regex.Replace(filter, @"\.\*(?!\.)", "*");
        string candidate = filter;

        if (!TryParseParts(candidate, out string cPat, out int? starFilter, out string iPat))
        {
            if (normalized == filter || !TryParseParts(normalized, out cPat, out starFilter, out iPat))
            {
                return false;
            }
        }

        if (starFilter.HasValue)
        {
            bool hasMatchingTier = item.Tiers.Count > 0
                ? item.Tiers.Any(t => t.Stars == starFilter.Value)
                : item.Stars == starFilter.Value;

            if (!hasMatchingTier)
            {
                matched = false;
                return true;
            }
        }

        bool cOk = MatchesPart(cPat, item.CreaturePrefab, item.CreatureName);
        bool iOk = MatchesPart(iPat, item.ItemPrefab, item.ItemName);
        matched = cOk && iOk;
        return true;
    }

    private static bool IsStarToken(string s) => s.Length == 0 || s == "*" || int.TryParse(s, out _);

    private static bool TryParseParts(string text, out string creaturePat, out int? starLevel, out string itemPat)
    {
        creaturePat = string.Empty;
        starLevel = null;
        itemPat = string.Empty;

        var parts = text.Split('.').Select(p => p.Trim()).ToList();
        while (parts.Count > 2 && (parts[^1] == "" || parts[^1] == "*") && !(parts.Count == 3 && IsStarToken(parts[1])))
        {
            parts.RemoveAt(parts.Count - 1);
        }

        if (parts.Count == 2)
        {
            creaturePat = parts[0];
            if (parts[1].Length > 0 && int.TryParse(parts[1], out int st))
            {
                starLevel = st;
                itemPat = string.Empty;
            }
            else
            {
                itemPat = parts[1];
            }
            return true;
        }

        if (parts.Count == 3 && IsStarToken(parts[1]))
        {
            creaturePat = parts[0];
            if (parts[1].Length > 0 && int.TryParse(parts[1], out int st))
            {
                starLevel = st;
            }
            itemPat = parts[2];
            return true;
        }

        return false;
    }

    private static bool MatchesPart(string pattern, string prefab, string displayName)
    {
        if (string.IsNullOrEmpty(pattern) || pattern == "*") return true;
        if (prefab.Equals(pattern, StringComparison.OrdinalIgnoreCase) ||
            displayName.Equals(pattern, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        return WildcardContains(prefab, pattern) || WildcardContains(displayName, pattern);
    }

    private static bool WildcardContains(string input, string pattern)
    {
        if (string.IsNullOrEmpty(input)) return false;
        if (!pattern.Contains('*'))
        {
            return input.Contains(pattern, StringComparison.OrdinalIgnoreCase);
        }

        string regexPattern = Regex.Escape(pattern).Replace("\\*", ".*");
        return Regex.IsMatch(input, regexPattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
