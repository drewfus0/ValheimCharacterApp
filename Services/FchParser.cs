using System;
using System.Collections.Generic;
using System.IO;
using ValheimCharacterApp.Models;

namespace ValheimCharacterApp.Services;

public static class FchParser
{
    private static readonly string[] DifficultyNames =
    {
        "Raw (All)", "Very Easy", "Easy", "Casual", "Normal", "Hard", "Hardcore", "Immersive", "Hammer", "Custom"
    };

    private static readonly string[] StatNames =
    {
        "Deaths", "CraftsOrUpgrades", "Builds", "Jumps", "Cheats", "EnemyHits", "EnemyKills",
        "EnemyKillsLastHits", "PlayerHits", "PlayerKills", "HitsTakenEnemies", "HitsTakenPlayers",
        "ItemsPickedUp", "Crafts", "Upgrades", "PortalsUsed", "DistanceTraveled", "DistanceWalk",
        "DistanceRun", "DistanceSail", "DistanceAir", "TimeInBase", "TimeOutOfBase", "Sleep",
        "ItemStandUses", "ArmorStandUses", "WorldLoads", "TreeChops", "Tree", "TreeTier0",
        "TreeTier1", "TreeTier2", "TreeTier3", "TreeTier4", "TreeTier5", "LogChops", "Logs",
        "MineHits", "Mines", "MineTier0", "MineTier1", "MineTier2", "MineTier3", "MineTier4",
        "MineTier5", "RavenHits", "RavenTalk", "RavenAppear", "CreatureTamed", "FoodEaten",
        "SkeletonSummons", "ArrowsShot", "TombstonesOpenedOwn", "TombstonesOpenedOther", "TombstonesFit",
        "DeathByUndefined", "DeathByEnemyHit", "DeathByPlayerHit", "DeathByFall", "DeathByDrowning",
        "DeathByBurning", "DeathByFreezing", "DeathByPoisoned", "DeathBySmoke", "DeathByWater",
        "DeathByEdgeOfWorld", "DeathByImpact", "DeathByCart", "DeathByTree", "DeathBySelf",
        "DeathByStructural", "DeathByTurret", "DeathByBoat", "DeathByStalagtite", "DoorsOpened",
        "DoorsClosed", "BeesHarvested", "SapHarvested", "TurretAmmoAdded", "TurretTrophySet",
        "TrapArmed", "TrapTriggered", "PlaceStacks", "PortalDungeonIn", "PortalDungeonOut",
        "BossKills", "BossLastHits", "SetGuardianPower", "SetPowerEikthyr", "SetPowerElder",
        "SetPowerBonemass", "SetPowerModer", "SetPowerYagluth", "SetPowerQueen", "SetPowerAshlands",
        "SetPowerDeepNorth", "UseGuardianPower", "UsePowerEikthyr", "UsePowerElder", "UsePowerBonemass",
        "UsePowerModer", "UsePowerYagluth", "UsePowerQueen", "UsePowerAshlands", "UsePowerDeepNorth",
        "DeathByCatapult", "DeathByCinderFire", "DeathByAshlandsOcean", "DeathByIncinerator", "CraftFood",
        "CraftFoodBonus", "CraftGrill", "CraftGrillBurnt", "CraftGrillBonus", "CraftWeapon",
        "CraftArmor", "CraftTrinket", "CraftAmmo", "CraftMaterial", "CraftTool",
        "CraftTorch", "CraftBait", "CraftOther", "HarvestCrop", "HarvestBerry",
        "HarvestMushroom", "HarvestVine", "HarvestBonus", "ConsecutiveDaysSurvived", "ConsecutiveDaysSurvivedMax",
        "MaxBuildingHeight", "MaxBuildingHeightWorld", "MaxComfort", "TreasureBuriedFound", "TreasureDungeonFound",
        "TreasureLocationFound", "LeviathanSink", "LavaLeviathanSink", "ExploreNorth", "ExploreSouth",
        "ExploreEast", "ExploreWest", "ExploreNorthNoMap", "ExploreSouthNoMap", "ExploreEastNoMap",
        "ExploreWestNoMap", "BossKillMultiplayer", "BossKillSolo", "VillagePointsMax", "DeepestDungeon",
        "DistanceSailHelm", "PlayerSpawn", "DeathByTreeTier0", "DeathByTreeTier1", "DeathByTreeTier2",
        "DeathByTreeTier3", "DeathByTreeTier4", "DeathByTreeTier5", "FishHooked", "FishLost",
        "FishCaught", "FishCaughtTier0", "FishCaughtTier1", "FishCaughtTier2", "FishCaughtTier3",
        "FishCaughtTier4", "FishCaughtTier5", "FishCaughtTier6", "BuiltPieces", "BuiltPiecesNoDebt",
        "BuildPiecesRemoved", "BuildClusterMisc", "BuildClusterCrafting", "BuildClusterBuilding", "BuildClusterFloor",
        "BuildClusterWall", "BuildClusterRoof", "BuildClusterArchitecture", "BuildClusterFurniture", "BuildClusterLighting",
        "BuildClusterDecor", "BuildClusterStorage", "BuildClusterTransport", "BuildClusterFood", "BuildClusterMeads",
        "BuildClusterFeasts", "BuildClusterDefense", "BuildClusterStacks", "BuildClusterStairs", "BuildClusterDoors",
        "BuildClusterSeasonal", "TamedPetting", "TamedCommand", "TreeFir", "TreeOak",
        "TreePine", "TreeAshlands", "TreeYggdrasilShoot", "TreeSwamp", "TreeBeech",
        "TreeBirch", "TreeSnowFir", "TreeSnowPine", "DeathByDrawBridge", "DeathByAshlandsLava"
    };

    public static CharacterProfile Parse(string filePath)
    {
        var fileInfo = new FileInfo(filePath);
        if (!fileInfo.Exists)
        {
            throw new FileNotFoundException($"Valheim character save not found: {filePath}");
        }

        byte[] rawData;
        using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            rawData = new byte[fs.Length];
            fs.ReadExactly(rawData, 0, rawData.Length);
        }

        if (rawData.Length < 4)
        {
            throw new InvalidDataException("Invalid .fch file: file too short");
        }

        int payloadLen = BitConverter.ToInt32(rawData, 0);
        if (payloadLen <= 0 || payloadLen > rawData.Length - 4)
        {
            throw new InvalidDataException($"Invalid payload length: {payloadLen}");
        }

        byte[] payload = new byte[payloadLen];
        Buffer.BlockCopy(rawData, 4, payload, 0, payloadLen);

        var profile = new CharacterProfile
        {
            FilePath = filePath,
            FileName = fileInfo.Name,
            FileSizeBytes = fileInfo.Length,
            LastFileModified = fileInfo.LastWriteTime
        };

        using var pkg = new ZPackage(payload);
        profile.SaveVersion = pkg.ReadInt();

        int numStats = 0;
        int numDiffs = 0;
        var diffStatsList = new List<float[]>();
        var diffKnownWorlds = new List<Dictionary<string, float>>();

        if (profile.SaveVersion >= 46) // DeepNorth or higher
        {
            numStats = pkg.ReadInt();
            numDiffs = pkg.ReadInt();

            for (int i = 0; i < numDiffs; i++)
            {
                float[] stats = new float[numStats];
                for (int j = 0; j < numStats; j++)
                {
                    stats[j] = pkg.ReadSingle();
                }
                diffStatsList.Add(stats);

                // Known worlds
                var worldsDict = ReadFloatDict(pkg);
                diffKnownWorlds.Add(worldsDict);

                // Known world keys
                ReadFloatDict(pkg);

                // Known commands
                ReadFloatDict(pkg);

                // Enemy stats (5 dicts)
                int enemyGroups = pkg.ReadInt();
                for (int g = 0; g < enemyGroups; g++)
                {
                    ReadFloatDict(pkg);
                }

                // Pickup stats
                ReadFloatDict(pkg);

                // Craft stats
                ReadFloatDict(pkg);

                // Pickable stats
                ReadFloatDict(pkg);

                // Food eaten stats
                ReadFloatDict(pkg);

                // Pieces placed stats
                ReadFloatDict(pkg);
            }
        }
        else if (profile.SaveVersion >= 38) // Stats2
        {
            numStats = pkg.ReadInt();
            float[] stats = new float[numStats];
            for (int j = 0; j < numStats; j++) stats[j] = pkg.ReadSingle();
            diffStatsList.Add(stats);
            diffKnownWorlds.Add(new Dictionary<string, float>());
        }

        profile.FirstSpawn = pkg.ReadBool();

        // World Data
        int worldCount = pkg.ReadInt();
        for (int w = 0; w < worldCount; w++)
        {
            long worldId = pkg.ReadLong();
            bool hasCustomSpawn = pkg.ReadBool();
            var spawnPt = pkg.ReadVector3();
            bool hasLogout = pkg.ReadBool();
            var logoutPt = pkg.ReadVector3();
            bool hasDeath = profile.SaveVersion >= 30 && pkg.ReadBool();
            var deathPt = profile.SaveVersion >= 30 ? pkg.ReadVector3() : (0f, 0f, 0f);
            var homePt = pkg.ReadVector3();

            bool hasMap = profile.SaveVersion >= 29 && pkg.ReadBool();
            byte[]? mapBytes = hasMap ? pkg.ReadByteArray() : null;

            profile.Worlds.Add(new WorldRecord
            {
                WorldId = worldId,
                WorldName = $"World {worldId}",
                HasCustomSpawn = hasCustomSpawn,
                SpawnPoint = spawnPt,
                HasLogoutPoint = hasLogout,
                LogoutPoint = logoutPt,
                HasDeathPoint = hasDeath,
                DeathPoint = deathPt,
                HomePoint = homePt,
                HasMapData = hasMap,
                MapDataBytes = mapBytes?.Length ?? 0
            });
        }

        profile.Name = pkg.ReadString();
        profile.PlayerId = pkg.ReadLong();
        profile.StartSeed = pkg.ReadString();

        if (profile.SaveVersion >= 38)
        {
            profile.UsedCheats = pkg.ReadBool();
            long unixCreated = pkg.ReadLong();
            try { profile.DateCreated = DateTimeOffset.FromUnixTimeSeconds(unixCreated).LocalDateTime; }
            catch { profile.DateCreated = DateTime.MinValue; }
        }

        bool hasPlayerData = pkg.ReadBool();
        if (hasPlayerData)
        {
            byte[] playerDataBytes = pkg.ReadByteArray();
            ParsePlayerData(playerDataBytes, profile);
        }

        // Process statistics into profile.Stats
        PopulateStats(profile, diffStatsList, diffKnownWorlds);

        // Evaluate achievements
        AchievementEvaluator.Evaluate(profile);

        return profile;
    }

    private static Dictionary<string, float> ReadFloatDict(ZPackage pkg)
    {
        int count = pkg.ReadInt();
        var dict = new Dictionary<string, float>(count, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < count; i++)
        {
            string k = pkg.ReadString();
            float v = pkg.ReadSingle();
            dict[k] = v;
        }
        return dict;
    }

    private static void ParsePlayerData(byte[] data, CharacterProfile profile)
    {
        using var pkg = new ZPackage(data);
        int pVer = pkg.ReadInt();

        if (pVer >= 7) // MaxHealth
        {
            profile.MaxHealth = pkg.ReadSingle();
        }
        profile.CurrentHealth = pkg.ReadSingle();

        if (pVer >= 10) // MaxStamina
        {
            profile.MaxStamina = pkg.ReadSingle();
            profile.CurrentStamina = profile.MaxStamina;
        }

        if (pVer >= 8 && pVer < 28) // FirstSpawn check
        {
            pkg.ReadBool();
        }

        if (pVer >= 20) // TimeSinceDeath
        {
            profile.TimeSinceDeath = pkg.ReadSingle();
        }

        if (pVer >= 23) // GuardianPower
        {
            profile.GuardianPower = pkg.ReadString();
            profile.GuardianPowerDisplayName = ItemDatabase.Instance.Localize(profile.GuardianPower, profile.GuardianPower);
        }

        if (pVer >= 24) // GuardianPowerCooldown
        {
            profile.GuardianPowerCooldown = pkg.ReadSingle();
        }

        // Inventory
        int invVer = pkg.ReadInt();
        int itemCount = pkg.ReadUShort();

        for (int i = 0; i < itemCount; i++)
        {
            float durability = pkg.ReadInt() * 0.01f;
            int gx = pkg.ReadByte();
            int gy = pkg.ReadByte();
            byte worldLevel = pkg.ReadByte();
            byte mask = pkg.ReadByte();

            bool pickedUp = (mask & 1) != 0;
            bool equipped = (mask & 2) != 0;
            int quality = (mask & 4) != 0 ? pkg.ReadUShort() : 1;
            int stack = (mask & 8) != 0 ? pkg.ReadUShort() : 1;
            int variant = (mask & 16) != 0 ? pkg.ReadInt() : 0;
            long crafterId = (mask & 32) != 0 ? pkg.ReadLong() : 0;
            string crafterName = (mask & 32) != 0 ? pkg.ReadString() : string.Empty;
            int prefabHash = (mask & 64) != 0 ? pkg.ReadInt() : 0;

            var customData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int customCount = (mask & 128) != 0 ? pkg.ReadNumItems() : 0;
            for (int c = 0; c < customCount; c++)
            {
                customData[pkg.ReadString()] = pkg.ReadString();
            }

            bool cheated = false;
            if (invVer >= 109) // ChunksNCheats
            {
                byte b2 = pkg.ReadByte();
                cheated = (b2 & 1) != 0;
            }

            var entry = ItemDatabase.Instance.GetItemByHash(prefabHash);

            profile.Inventory.Add(new InventoryItem
            {
                PrefabHash = prefabHash,
                PrefabName = entry.Prefab,
                DisplayName = entry.Name,
                Description = entry.Desc,
                Category = entry.Category,
                GridX = gx,
                GridY = gy,
                WorldLevel = worldLevel,
                IsPickedUp = pickedUp,
                IsEquipped = equipped,
                Quality = quality,
                Stack = stack,
                Variant = variant,
                CrafterId = crafterId,
                CrafterName = crafterName,
                Durability = durability,
                CustomData = customData,
                IsCheated = cheated
            });
        }

        // Known recipes
        int numRecipes = pkg.ReadInt();
        for (int r = 0; r < numRecipes; r++) profile.Compendium.KnownRecipes.Add(pkg.ReadString());

        // Known stations
        int numStations = pkg.ReadInt();
        for (int s = 0; s < numStations; s++)
        {
            string key = pkg.ReadString();
            int val = pkg.ReadInt();
            profile.Compendium.KnownStations[key] = val;
        }

        // Known materials
        int numMaterials = pkg.ReadInt();
        for (int m = 0; m < numMaterials; m++) profile.Compendium.KnownMaterials.Add(pkg.ReadString());

        // Tutorials
        if (pVer < 19 || pVer >= 21)
        {
            int numTutorials = pkg.ReadInt();
            for (int t = 0; t < numTutorials; t++) profile.Compendium.ShownTutorials.Add(pkg.ReadString());
        }

        // Uniques
        if (pVer >= 6)
        {
            int numUniques = pkg.ReadInt();
            for (int u = 0; u < numUniques; u++) profile.Compendium.Uniques.Add(pkg.ReadString());
        }

        // Trophies
        if (pVer >= 9)
        {
            int numTrophies = pkg.ReadInt();
            for (int tr = 0; tr < numTrophies; tr++) profile.Compendium.Trophies.Add(pkg.ReadString());
        }

        // Known biomes
        if (pVer >= 33 || pVer == 31)
        {
            int numBiomes = pkg.ReadInt();
            for (int b = 0; b < numBiomes; b++) profile.Compendium.KnownBiomes.Add(pkg.ReadString());
        }
        else if (pVer >= 18)
        {
            int numBiomes = pkg.ReadInt();
            for (int b = 0; b < numBiomes; b++) profile.Compendium.KnownBiomes.Add($"Biome {pkg.ReadInt()}");
        }

        // Known texts
        if (pVer >= 22)
        {
            int numTexts = pkg.ReadInt();
            for (int tx = 0; tx < numTexts; tx++)
            {
                string k = pkg.ReadString();
                string v = pkg.ReadString();
                profile.Compendium.KnownTexts[k] = v;
            }
        }

        // Appearance
        if (pVer >= 4)
        {
            profile.Beard = pkg.ReadString();
            profile.Hair = pkg.ReadString();
        }
        if (pVer >= 5)
        {
            profile.SkinColor = pkg.ReadVector3();
            profile.HairColor = pkg.ReadVector3();
        }
        if (pVer >= 11)
        {
            profile.PlayerModel = pkg.ReadInt();
        }

        // Foods
        if (pVer >= 12)
        {
            int numFoods = pkg.ReadInt();
            for (int f = 0; f < numFoods; f++)
            {
                if (pVer >= 14) // Food2
                {
                    string fname = pkg.ReadString();
                    float ftime = pVer >= 25 ? pkg.ReadSingle() : 0f;
                    string locName = ItemDatabase.Instance.Localize(fname, fname);
                    profile.ActiveFoods.Add(new FoodBuff
                    {
                        FoodName = fname,
                        DisplayName = locName,
                        RemainingSeconds = ftime
                    });
                }
            }
        }

        // Skills
        if (pVer >= 17)
        {
            int sVer = pkg.ReadInt();
            int sCount = pkg.ReadInt();
            for (int s = 0; s < sCount; s++)
            {
                int skillId = pkg.ReadInt();
                float sLevel = pkg.ReadSingle();
                float sAcc = sVer >= 2 ? pkg.ReadSingle() : 0f;
                string sName = GetSkillName(skillId);
                string sCat = skillId < 15 ? "Weapons & Combat" : "Survival & Movement";

                profile.Skills.Add(new SkillItem
                {
                    SkillId = skillId,
                    SkillName = sName,
                    Category = sCat,
                    Level = sLevel,
                    Accumulator = sAcc
                });
            }
        }

        // Eitr and Custom data
        if (pVer >= 26) // EitrStamina
        {
            int numCustom = pkg.ReadInt();
            for (int c = 0; c < numCustom; c++)
            {
                profile.CustomPlayerData[pkg.ReadString()] = pkg.ReadString();
            }

            profile.CurrentStamina = pkg.ReadSingle();
            profile.MaxEitr = pkg.ReadSingle();
            profile.CurrentEitr = pkg.ReadSingle();
        }
    }

    private static void PopulateStats(CharacterProfile profile, List<float[]> diffStatsList, List<Dictionary<string, float>> diffKnownWorlds)
    {
        for (int d = 0; d < diffStatsList.Count; d++)
        {
            float[] stats = diffStatsList[d];
            string diffName = d < DifficultyNames.Length ? DifficultyNames[d] : $"Difficulty {d}";

            for (int s = 0; s < stats.Length; s++)
            {
                float val = stats[s];
                if (val == 0f && d != 0 && d != 4) continue; // Only show non-zero for non-default diffs to avoid noise

                string statName = s < StatNames.Length ? StatNames[s] : $"Stat_{s}";
                string category = CategorizeStat(statName);
                string formatted = FormatStatValue(statName, val);

                profile.Stats.Add(new StatItem
                {
                    DifficultyIndex = d,
                    DifficultyName = diffName,
                    Category = category,
                    Name = FormatStatName(statName),
                    RawValue = val,
                    FormattedValue = formatted
                });

                // Update profile summary counters from Normal/Default diff (d == 4 or d == 0)
                if (d == 0 || d == 4)
                {
                    if (statName == "EnemyKills") profile.TotalKills = (int)val;
                    else if (statName == "Deaths") profile.TotalDeaths = (int)val;
                    else if (statName == "ConsecutiveDaysSurvivedMax") profile.TotalDaysSurvived = (int)val;
                    else if (statName == "Crafts") profile.TotalItemsCrafted = (int)val;
                    else if (statName == "BuiltPiecesNoDebt") profile.TotalStructuresBuilt = (int)val;
                }
            }

            // Calculate play time from known worlds
            if (d < diffKnownWorlds.Count)
            {
                float totalSecs = 0;
                foreach (var kvp in diffKnownWorlds[d])
                {
                    totalSecs += kvp.Value;
                    if (d == 0)
                    {
                        var matchingWorld = profile.Worlds.Find(w => w.WorldName.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase));
                        if (matchingWorld != null) matchingWorld.PlayTimeHours = kvp.Value / 3600f;
                    }
                }
                if (d == 0 || d == 4) profile.TotalHoursPlayed = totalSecs / 3600f;
            }
        }
    }

    private static string CategorizeStat(string stat)
    {
        if (stat.Contains("Kill") || stat.Contains("Hit") || stat.Contains("Boss") || stat.Contains("Arrow")) return "Combat";
        if (stat.Contains("Death")) return "Mortality";
        if (stat.Contains("Distance") || stat.Contains("Explore") || stat.Contains("Time") || stat.Contains("World") || stat.Contains("Sleep")) return "Exploration & Travel";
        if (stat.Contains("Craft") || stat.Contains("Upgrade") || stat.Contains("Build") || stat.Contains("Pieces")) return "Crafting & Building";
        if (stat.Contains("Harvest") || stat.Contains("Tree") || stat.Contains("Mine") || stat.Contains("Log") || stat.Contains("Fish") || stat.Contains("Food") || stat.Contains("Bees")) return "Gathering & Agriculture";
        return "General";
    }

    private static string FormatStatName(string stat)
    {
        // Insert space before capital letters
        return System.Text.RegularExpressions.Regex.Replace(stat, "(\\B[A-Z])", " $1");
    }

    private static string FormatStatValue(string stat, float val)
    {
        if (stat.StartsWith("Distance"))
        {
            if (val >= 1000f) return $"{val / 1000f:N1} km";
            return $"{val:N0} m";
        }
        if (stat.StartsWith("Time"))
        {
            float hours = val / 3600f;
            return $"{hours:N1} hrs";
        }
        return $"{val:N0}";
    }

    private static string GetSkillName(int id) => id switch
    {
        0 => "None",
        1 => "Swords",
        2 => "Knives",
        3 => "Clubs",
        4 => "Polearms",
        5 => "Spears",
        6 => "Blocking",
        7 => "Axes",
        8 => "Bows",
        9 => "Elemental Magic",
        10 => "Blood Magic",
        11 => "Unarmed",
        12 => "Pickaxes",
        13 => "Woodcutting",
        14 => "Crossbows",
        100 => "Jump",
        101 => "Sneak",
        102 => "Run",
        103 => "Swim",
        104 => "Fishing",
        105 => "Cooking",
        106 => "Farming",
        107 => "Crafting",
        108 => "Dodge",
        110 => "Ride",
        _ => $"Skill {id}"
    };
}
