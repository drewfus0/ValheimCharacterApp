using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ValheimCharacterApp.Models;

namespace ValheimCharacterApp.Services;

public static partial class FchParser
{
    [GeneratedRegex("(\\B[A-Z])")]
    private static partial Regex PascalCaseWordSplitRegex();

    public static readonly string[] DifficultyNames =
    {
        "Raw (All)", "Any", "Hammer", "Casual", "Very Easy", "Easy", "Default", "Hard", "Very Hard", "Hardcore"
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

    private static readonly Dictionary<string, int> StatIndexMap = BuildStatIndexMap();

    private static Dictionary<string, int> BuildStatIndexMap()
    {
        var map = new Dictionary<string, int>(StatNames.Length, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < StatNames.Length; i++)
        {
            map[StatNames[i]] = i;
        }
        return map;
    }

    public static int GetStatIndex(string statName) =>
        StatIndexMap.TryGetValue(statName, out int idx) ? idx : -1;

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
        var diffEnemyKills = new List<Dictionary<string, float>>();
        var diffItemPickups = new List<Dictionary<string, float>>();
        var diffItemCrafts = new List<Dictionary<string, float>>();
        var diffPickables = new List<Dictionary<string, float>>();
        var diffFoodEaten = new List<Dictionary<string, float>>();
        var diffPiecesPlaced = new List<Dictionary<string, float>>();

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
                var worldKeys = ReadFloatDict(pkg);
                foreach (var kvp in worldKeys)
                {
                    if (!profile.KnownWorldKeys.ContainsKey(kvp.Key) || kvp.Value > profile.KnownWorldKeys[kvp.Key])
                    {
                        profile.KnownWorldKeys[kvp.Key] = kvp.Value;
                    }
                }

                // Known commands
                ReadFloatDict(pkg);

                // Enemy stats (5 dicts: 0=Total, 1=Unarmed, 2=Magic, 3=Ranged, 4=Melee)
                int enemyGroups = pkg.ReadInt();
                Dictionary<string, float> mainEnemyKills = new(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, float> unarmedKills = new(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, float> magicKills = new(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, float> rangedKills = new(StringComparer.OrdinalIgnoreCase);
                Dictionary<string, float> meleeKills = new(StringComparer.OrdinalIgnoreCase);
                for (int g = 0; g < enemyGroups; g++)
                {
                    var ed = ReadFloatDict(pkg);
                    if (g == 0) // Total enemy kills
                    {
                        mainEnemyKills = ed;
                        foreach (var kvp in ed)
                        {
                            if (!profile.EnemyKillsByType.ContainsKey(kvp.Key) || kvp.Value > profile.EnemyKillsByType[kvp.Key])
                            {
                                profile.EnemyKillsByType[kvp.Key] = kvp.Value;
                            }
                        }
                    }
                    else if (g == 1) unarmedKills = ed;
                    else if (g == 2) magicKills = ed;
                    else if (g == 3) rangedKills = ed;
                    else if (g == 4) meleeKills = ed;
                }
                diffEnemyKills.Add(mainEnemyKills);

                // Pickup stats
                var pickups = ReadFloatDict(pkg);
                diffItemPickups.Add(pickups);
                foreach (var kvp in pickups)
                {
                    if (!profile.ItemPickups.ContainsKey(kvp.Key) || kvp.Value > profile.ItemPickups[kvp.Key])
                    {
                        profile.ItemPickups[kvp.Key] = kvp.Value;
                    }
                }

                // Craft stats
                var crafts = ReadFloatDict(pkg);
                diffItemCrafts.Add(crafts);
                foreach (var kvp in crafts)
                {
                    if (!profile.ItemsCrafted.ContainsKey(kvp.Key) || kvp.Value > profile.ItemsCrafted[kvp.Key])
                    {
                        profile.ItemsCrafted[kvp.Key] = kvp.Value;
                    }
                }

                // Pickable stats
                var pickables = ReadFloatDict(pkg);
                diffPickables.Add(pickables);
                foreach (var kvp in pickables)
                {
                    if (!profile.PickablesHarvested.ContainsKey(kvp.Key) || kvp.Value > profile.PickablesHarvested[kvp.Key])
                    {
                        profile.PickablesHarvested[kvp.Key] = kvp.Value;
                    }
                }

                // Food eaten stats
                var foods = ReadFloatDict(pkg);
                diffFoodEaten.Add(foods);
                foreach (var kvp in foods)
                {
                    if (!profile.FoodsConsumed.ContainsKey(kvp.Key) || kvp.Value > profile.FoodsConsumed[kvp.Key])
                    {
                        profile.FoodsConsumed[kvp.Key] = kvp.Value;
                    }
                }

                // Pieces placed stats
                var pieces = ReadFloatDict(pkg);
                diffPiecesPlaced.Add(pieces);
                foreach (var kvp in pieces)
                {
                    if (!profile.PiecesPlaced.ContainsKey(kvp.Key) || kvp.Value > profile.PiecesPlaced[kvp.Key])
                    {
                        profile.PiecesPlaced[kvp.Key] = kvp.Value;
                    }
                }

                profile.DifficultySets.Add(new DifficultyStatSet
                {
                    DifficultyIndex = i,
                    DifficultyName = i < DifficultyNames.Length ? DifficultyNames[i] : $"Difficulty {i}",
                    Stats = stats,
                    KnownWorlds = worldsDict,
                    KnownWorldKeys = worldKeys,
                    EnemyKillsTotal = mainEnemyKills,
                    EnemyKillsUnarmed = unarmedKills,
                    EnemyKillsMagic = magicKills,
                    EnemyKillsRanged = rangedKills,
                    EnemyKillsMelee = meleeKills,
                    ItemsPickedUp = pickups,
                    ItemsCrafted = crafts,
                    PickablesHarvested = pickables,
                    FoodsEaten = foods,
                    PiecesBuilt = pieces
                });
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

        if (profile.SaveVersion >= 40)
        {
            profile.FirstSpawn = pkg.ReadBool();
        }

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

            var wr = new WorldRecord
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
                MapDataBytes = mapBytes?.Length ?? 0,
                RawMapBytes = mapBytes
            };

            if (mapBytes != null && mapBytes.Length > 8)
            {
                var (pins, mapData) = ParseWorldMap(mapBytes);
                wr.Pins = pins;
                wr.MapData = mapData;
            }

            profile.Worlds.Add(wr);
        }

        profile.Name = pkg.ReadString();
        profile.PlayerId = pkg.ReadLong();
        profile.StartSeed = pkg.ReadString();

        // Mark map pins created by this character
        foreach (var w in profile.Worlds)
        {
            foreach (var pin in w.Pins)
            {
                pin.IsCreatedByMe = pin.OwnerId == 0 || pin.OwnerId == profile.PlayerId;
            }
        }

        if (profile.SaveVersion >= 38)
        {
            profile.UsedCheats = pkg.ReadBool();
            long unixCreated = pkg.ReadLong();
            try { profile.DateCreated = DateTimeOffset.FromUnixTimeSeconds(unixCreated).LocalDateTime; }
            catch { profile.DateCreated = new DateTime(2021, 2, 2); }

            if (profile.SaveVersion < 46 && profile.SaveVersion != 44)
            {
                var worldsDict = ReadFloatDict(pkg);
                diffKnownWorlds.Add(worldsDict);

                var keysDict = ReadFloatDict(pkg);
                foreach (var kvp in keysDict)
                {
                    if (!profile.KnownWorldKeys.ContainsKey(kvp.Key) || kvp.Value > profile.KnownWorldKeys[kvp.Key])
                    {
                        profile.KnownWorldKeys[kvp.Key] = kvp.Value;
                    }
                }

                ReadFloatDict(pkg); // known commands

                if (profile.SaveVersion >= 42) // CallToArms
                {
                    var ed = ReadFloatDict(pkg);
                    foreach (var kvp in ed)
                    {
                        if (!profile.EnemyKillsByType.ContainsKey(kvp.Key) || kvp.Value > profile.EnemyKillsByType[kvp.Key])
                        {
                            profile.EnemyKillsByType[kvp.Key] = kvp.Value;
                        }
                    }

                    var pickups = ReadFloatDict(pkg);
                    foreach (var kvp in pickups)
                    {
                        if (!profile.ItemPickups.ContainsKey(kvp.Key) || kvp.Value > profile.ItemPickups[kvp.Key])
                        {
                            profile.ItemPickups[kvp.Key] = kvp.Value;
                        }
                    }

                    var crafts = ReadFloatDict(pkg); // itemCraftStats
                    foreach (var kvp in crafts)
                    {
                        if (!profile.ItemsCrafted.ContainsKey(kvp.Key) || kvp.Value > profile.ItemsCrafted[kvp.Key])
                        {
                            profile.ItemsCrafted[kvp.Key] = kvp.Value;
                        }
                    }
                }
            }

            if (profile.SaveVersion < 46 && diffStatsList.Count > 0)
            {
                profile.DifficultySets.Add(new DifficultyStatSet
                {
                    DifficultyIndex = 0,
                    DifficultyName = DifficultyNames[0],
                    Stats = diffStatsList[0],
                    KnownWorlds = diffKnownWorlds.LastOrDefault() ?? new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase),
                    KnownWorldKeys = new Dictionary<string, float>(profile.KnownWorldKeys, StringComparer.OrdinalIgnoreCase),
                    EnemyKillsTotal = new Dictionary<string, float>(profile.EnemyKillsByType, StringComparer.OrdinalIgnoreCase),
                    ItemsPickedUp = new Dictionary<string, float>(profile.ItemPickups, StringComparer.OrdinalIgnoreCase),
                    ItemsCrafted = new Dictionary<string, float>(profile.ItemsCrafted, StringComparer.OrdinalIgnoreCase)
                });
            }
        }
        else
        {
            // Matches PlayerProfile.LoadPlayerFromDisk legacy fallback (Valheim EA launch date)
            profile.DateCreated = new DateTime(2021, 2, 2);
        }

        bool hasPlayerData = pkg.ReadBool();
        if (hasPlayerData)
        {
            byte[] playerDataBytes = pkg.ReadByteArray();
            ParsePlayerData(playerDataBytes, profile);
        }

        // Process statistics into profile.Stats
        PopulateStats(profile, diffStatsList, diffKnownWorlds, diffEnemyKills, diffItemPickups, diffItemCrafts, diffPickables, diffFoodEaten, diffPiecesPlaced);

        // Populate stations, runestones, and tutorials
        PopulateCompendiumAndStations(profile);

        // Populate rare creature drop counters (Valheim 1.0.20+)
        DropCounterService.PopulateDropCounters(profile);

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
        profile.PlayerDataVersion = pVer;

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
        if (invVer >= 108) // Version.Item.Smaller (Modern bitpacked format)
        {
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
        }
        else // Legacy inventory format (pre-Ashlands)
        {
            int itemCount = pkg.ReadInt();
            for (int i = 0; i < itemCount; i++)
            {
                string prefabName = pkg.ReadString();
                int stack = pkg.ReadInt();
                float durability = pkg.ReadSingle();
                var (gx, gy) = pkg.ReadVector2i();
                bool equipped = pkg.ReadBool();
                int quality = invVer >= 101 ? pkg.ReadInt() : 1;
                int variant = invVer >= 102 ? pkg.ReadInt() : 0;
                long crafterId = invVer >= 103 ? pkg.ReadLong() : 0;
                string crafterName = invVer >= 103 ? pkg.ReadString() : string.Empty;

                var customData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (invVer >= 104)
                {
                    int customCount = pkg.ReadInt();
                    for (int c = 0; c < customCount; c++)
                    {
                        customData[pkg.ReadString()] = pkg.ReadString();
                    }
                }

                int worldLevel = invVer >= 105 ? pkg.ReadInt() : 0;
                bool pickedUp = invVer >= 106 && pkg.ReadBool();
                bool cheated = (invVer == 107 || invVer >= 109) && pkg.ReadBool();

                if (!string.IsNullOrEmpty(prefabName))
                {
                    var entry = ItemDatabase.Instance.GetItemByPrefab(prefabName);
                    profile.Inventory.Add(new InventoryItem
                    {
                        PrefabHash = ValheimHash.GetStableHashCode(prefabName),
                        PrefabName = prefabName,
                        DisplayName = entry.Name,
                        Description = entry.Desc,
                        Category = entry.Category,
                        GridX = gx,
                        GridY = gy,
                        WorldLevel = (byte)worldLevel,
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
            }
        }

        // Known recipes
        int numRecipes = pkg.ReadInt();
        for (int r = 0; r < numRecipes; r++) profile.Compendium.KnownRecipes.Add(pkg.ReadString());

        // Known stations
        if (pVer < 15) // Stations
        {
            int numStations = pkg.ReadInt();
            for (int s = 0; s < numStations; s++) pkg.ReadString();
        }
        else
        {
            int numStations = pkg.ReadInt();
            for (int s = 0; s < numStations; s++)
            {
                string key = pkg.ReadString();
                int val = pkg.ReadInt();
                profile.Compendium.KnownStations[key] = val;
            }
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

        // Determine inventory dimensions from Valheim pocket upgrades (m_uniques: "invrows N", "invslot1", "invslot2")
        // Base Valheim inventory is 8x4 (Humanoid.DefaultInventoryWidth = 8, DefaultInventoryHeight = 4).
        // "invslot1" = Wider Pockets (+1 row), "invslot2" = Deeper Pockets (+1 row).
        int? parsedInvRows = null;
        foreach (var unique in profile.Compendium.Uniques)
        {
            if (unique.Equals("invslot1", StringComparison.OrdinalIgnoreCase))
            {
                profile.HasWiderPockets = true;
            }
            else if (unique.Equals("invslot2", StringComparison.OrdinalIgnoreCase))
            {
                profile.HasDeeperPockets = true;
            }
            else if (unique.StartsWith("invrows ", StringComparison.OrdinalIgnoreCase) &&
                     int.TryParse(unique.AsSpan(8).Trim(), out int rowsVal) &&
                     rowsVal > 0)
            {
                parsedInvRows = parsedInvRows.HasValue ? Math.Max(parsedInvRows.Value, rowsVal) : rowsVal;
            }
        }

        int expectedRows = 4 + (profile.HasWiderPockets ? 1 : 0) + (profile.HasDeeperPockets ? 1 : 0);
        int invRows = parsedInvRows.HasValue ? Math.Max(parsedInvRows.Value, expectedRows) : expectedRows;
        int invCols = 8;

        // Also ensure no inventory item (e.g. from modded or console-resized inventories) is clipped off-grid
        foreach (var item in profile.Inventory)
        {
            if (item.GridX + 1 > invCols) invCols = item.GridX + 1;
            if (item.GridY + 1 > invRows) invRows = item.GridY + 1;
        }

        profile.InventoryWidth = invCols;
        profile.InventoryHeight = invRows;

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
                string sCat = GetSkillCategory(skillId);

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

        // Build menu UI state (PlayerData v33+)
        if (pVer >= 33 && pkg.HasMoreBytes)
        {
            profile.BuildMenuState = pkg.ReadByteArray();
        }

        // Persistent rare drop counters & Forge of Potential upgrade seeds (PlayerData v34+, Valheim 1.0.20+)
        if (pVer >= 34 && pkg.HasMoreBytes)
        {
            int counterCount = pkg.ReadInt();
            if (counterCount > 0 && counterCount <= 100000)
            {
                for (int i = 0; i < counterCount && pkg.HasMoreBytes; i++)
                {
                    int key = pkg.ReadInt();
                    int val = pkg.ReadInt();
                    profile.PseudoDropCounters[key] = val;
                }
            }

            if (pkg.HasMoreBytes)
            {
                int seedCount = pkg.ReadInt();
                if (seedCount > 0 && seedCount <= 100000)
                {
                    for (int i = 0; i < seedCount && pkg.HasMoreBytes; i++)
                    {
                        int key = pkg.ReadInt();
                        int val = pkg.ReadInt();
                        profile.ItemUpgradeSeeds[key] = val;
                    }
                }
            }
        }
    }

    private static void PopulateStats(
        CharacterProfile profile,
        List<float[]> diffStatsList,
        List<Dictionary<string, float>> diffKnownWorlds,
        List<Dictionary<string, float>> diffEnemyKills,
        List<Dictionary<string, float>> diffItemPickups,
        List<Dictionary<string, float>> diffItemCrafts,
        List<Dictionary<string, float>> diffPickables,
        List<Dictionary<string, float>> diffFoodEaten,
        List<Dictionary<string, float>> diffPiecesPlaced)
    {
        for (int d = 0; d < diffStatsList.Count; d++)
        {
            float[] stats = diffStatsList[d];
            string diffName = d < DifficultyNames.Length ? DifficultyNames[d] : $"Difficulty {d}";

            for (int s = 0; s < stats.Length; s++)
            {
                float val = stats[s];
                if (val == 0f && d != 0 && d != 6) continue; // Only show non-zero for non-default diffs to avoid noise

                string statName = s < StatNames.Length ? StatNames[s] : $"Stat_{s}";
                string category = s < PrecomputedStatCategories.Length ? PrecomputedStatCategories[s] : CategorizeStat(statName);
                string displayName = s < PrecomputedFormattedStatNames.Length ? PrecomputedFormattedStatNames[s] : FormatStatName(statName);
                int catOrder = GetStatCategorySortOrder(category);
                string formatted = FormatStatValue(statName, val);

                profile.Stats.Add(new StatItem
                {
                    DifficultyIndex = d,
                    DifficultyName = diffName,
                    Category = category,
                    CategorySortOrder = catOrder,
                    Name = displayName,
                    RawValue = val,
                    FormattedValue = formatted
                });

                // Update summary counters strictly from Raw (d == 0) or Default (d == 6), avoiding zero overwriting
                if (d == 0 || (d == 6 && profile.TotalKills == 0))
                {
                    if (statName == "EnemyKills") profile.TotalKills = Math.Max(profile.TotalKills, (int)val);
                    else if (statName == "Deaths") profile.TotalDeaths = Math.Max(profile.TotalDeaths, (int)val);
                    else if (statName == "ConsecutiveDaysSurvived") profile.CurrentDaysSurvived = Math.Max(profile.CurrentDaysSurvived, (int)val);
                    else if (statName == "ConsecutiveDaysSurvivedMax") profile.TotalDaysSurvived = Math.Max(profile.TotalDaysSurvived, (int)val);
                    else if (statName == "Crafts") profile.TotalItemsCrafted = Math.Max(profile.TotalItemsCrafted, (int)val);
                    else if (statName == "BuiltPiecesNoDebt") profile.TotalStructuresBuilt = Math.Max(profile.TotalStructuresBuilt, (int)val);
                }
                else if (statName == "ConsecutiveDaysSurvived")
                {
                    profile.CurrentDaysSurvived = Math.Max(profile.CurrentDaysSurvived, (int)val);
                }
            }
        }

        // Add detailed item-level game statistics
        AddDictStats(profile, diffItemCrafts, "Items Crafted", "$item_");
        AddDictStats(profile, diffPickables, "Harvested & Foraged", "$item_");
        AddDictStats(profile, diffFoodEaten, "Food Consumed", "$item_");
        AddDictStats(profile, diffPiecesPlaced, "Building Pieces", "$piece_");
        AddDictStats(profile, diffEnemyKills, "Enemy Kills", "$enemy_");
        AddDictStats(profile, diffItemPickups, "Items Picked Up", "$item_");

        // Pre-aggregate, sort, and search-index statistics on the background thread
        BuildStatIndexes(profile);

        // Resolve World Names and Play Times
        var knownWorlds = diffKnownWorlds.Count > 0 ? diffKnownWorlds[0] : new Dictionary<string, float>();
        profile.KnownWorldPlayTimes = new Dictionary<string, float>(knownWorlds, StringComparer.OrdinalIgnoreCase);

        float totalSecs = 0;
        foreach (var kvp in knownWorlds)
        {
            totalSecs += kvp.Value;
        }
        profile.TotalHoursPlayed = totalSecs / 3600f;

        ResolveWorldLinks(profile);
    }

    public static void ResolveWorldLinks(CharacterProfile profile)
    {
        var discoveredWorlds = CharacterFileService.DiscoverWorlds();
        var manualLinks = WorldLinkStorageService.Instance.LoadLinks();
        var knownWorlds = profile.KnownWorldPlayTimes;

        // Remove any previously synthesized stats-only entries (WorldId == 0) before re-resolving
        profile.Worlds.RemoveAll(w => w.WorldId == 0);

        // Reset names, playtimes, and link sources for all real .fch map records
        foreach (var w in profile.Worlds)
        {
            w.WorldName = $"World {w.WorldId}";
            w.PlayTimeHours = 0f;
            w.LinkSource = "Unlinked";
        }

        // 1. Apply manual user links (highest priority, persisted in world_links.json)
        foreach (var w in profile.Worlds)
        {
            if (manualLinks.TryGetValue(w.WorldId, out string? manualName) && !string.IsNullOrWhiteSpace(manualName))
            {
                w.WorldName = manualName;
                w.LinkSource = "Manual";
            }
        }

        // 2. Match remaining worlds by WorldId from discovered local/steam .fwl files
        foreach (var w in profile.Worlds)
        {
            if (w.LinkSource != "Unlinked") continue;
            if (discoveredWorlds.TryGetValue(w.WorldId, out string? realName) && !string.IsNullOrWhiteSpace(realName))
            {
                w.WorldName = realName;
                w.LinkSource = "LocalFwl";
            }
        }

        // 3. Match playtime by exact WorldName against knownWorlds
        var matchedKnownWorlds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var w in profile.Worlds)
        {
            if (knownWorlds.TryGetValue(w.WorldName, out float secs))
            {
                w.PlayTimeHours = secs / 3600f;
                matchedKnownWorlds.Add(w.WorldName);
            }
        }

        // 4. For any worlds still unlinked (e.g. dedicated/friend servers without a manual link or local .fwl),
        // correlate modern map records (MapVer >= 7) with remaining knownWorlds by MapVersion & activity vs playtime.
        var unresolvedCandidates = profile.Worlds
            .Where(w => w.LinkSource == "Unlinked" && (w.MapData?.Version ?? 0) >= 7)
            .OrderByDescending(w => w.MapData?.Version ?? 0)
            .ThenByDescending(w => (w.MapData?.OwnExploredCount ?? 0) + (w.Pins.Count * 50))
            .ThenByDescending(w => w.MapData?.OthersExploredCount ?? 0)
            .ToList();

        var unmatchedKnown = knownWorlds
            .Where(kvp => !matchedKnownWorlds.Contains(kvp.Key))
            .OrderByDescending(kvp => kvp.Value)
            .ToList();

        for (int i = 0; i < Math.Min(unresolvedCandidates.Count, unmatchedKnown.Count); i++)
        {
            unresolvedCandidates[i].WorldName = unmatchedKnown[i].Key;
            unresolvedCandidates[i].PlayTimeHours = unmatchedKnown[i].Value / 3600f;
            unresolvedCandidates[i].LinkSource = "Auto";
            matchedKnownWorlds.Add(unmatchedKnown[i].Key);
        }

        // 5. Add any remaining known worlds from m_knownWorlds that aren't linked to a map record
        foreach (var kvp in knownWorlds)
        {
            if (!matchedKnownWorlds.Contains(kvp.Key) && !profile.Worlds.Any(w => w.WorldName.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase)))
            {
                profile.Worlds.Add(new WorldRecord
                {
                    WorldId = 0,
                    WorldName = kvp.Key,
                    PlayTimeHours = kvp.Value / 3600f,
                    LinkSource = "StatsOnly"
                });
            }
        }
    }

    private static readonly string[] PrecomputedStatCategories = BuildPrecomputedStatCategories();
    private static readonly string[] PrecomputedFormattedStatNames = BuildPrecomputedFormattedStatNames();

    private static string[] BuildPrecomputedStatCategories()
    {
        var arr = new string[StatNames.Length];
        for (int i = 0; i < StatNames.Length; i++)
        {
            arr[i] = CategorizeStat(StatNames[i]);
        }
        return arr;
    }

    private static string[] BuildPrecomputedFormattedStatNames()
    {
        var arr = new string[StatNames.Length];
        for (int i = 0; i < StatNames.Length; i++)
        {
            arr[i] = FormatStatName(StatNames[i]);
        }
        return arr;
    }

    public static int GetStatCategorySortOrder(string cat) => cat switch
    {
        "Combat" => 1,
        "Enemy Kills" => 2,
        "Mortality" => 3,
        "Crafting & Building" => 4,
        "Items Crafted" => 5,
        "Building Pieces" => 6,
        "Gathering & Agriculture" => 7,
        "Harvested & Foraged" => 8,
        "Food Consumed" => 9,
        "Exploration & Travel" => 10,
        "Items Picked Up" => 11,
        _ => 12
    };

    private static int GetDifficultyRank(int idx) => idx switch
    {
        9 => 90, // Hardcore
        8 => 80, // Very Hard
        7 => 70, // Hard
        6 => 60, // Default
        5 => 50, // Easy
        4 => 40, // Very Easy
        3 => 30, // Casual
        2 => 20, // Hammer
        1 => 10, // Any
        0 => 0,  // Raw (All)
        _ => idx
    };

    private static int CompareStatItems(StatItem a, StatItem b)
    {
        int cmp = a.CategorySortOrder.CompareTo(b.CategorySortOrder);
        return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
    }

    private static void BuildStatIndexes(CharacterProfile profile)
    {
        var rawStats = profile.Stats;
        if (rawStats.Count == 0)
        {
            return;
        }

        // 1. O(N) bucketing by (Category, Name) across 10 difficulties and by DifficultyName
        var grouped = new Dictionary<(string Category, string Name), (StatItem Sample, StatItem?[] Slots)>(rawStats.Count / 2);
        var byDifficulty = new Dictionary<string, List<StatItem>>(DifficultyNames.Length, StringComparer.OrdinalIgnoreCase);

        var sb = new StringBuilder(160);

        for (int i = 0; i < rawStats.Count; i++)
        {
            var s = rawStats[i];

            // Build per-difficulty standalone view item (non-mutating, pre-populated)
            var singleEntry = new DifficultyValueEntry
            {
                DifficultyIndex = s.DifficultyIndex,
                DifficultyName = s.DifficultyName,
                RawValue = s.RawValue,
                FormattedValue = s.FormattedValue
            };
            var singleDisplay = new List<DifficultyValueEntry>(1) { singleEntry };

            var perDiffItem = new StatItem
            {
                DifficultyIndex = s.DifficultyIndex,
                DifficultyName = s.DifficultyName,
                DifficultySummary = s.DifficultyName,
                Category = s.Category,
                CategorySortOrder = s.CategorySortOrder,
                Name = s.Name,
                RawValue = s.RawValue,
                FormattedValue = s.FormattedValue,
                DisplayValues = singleDisplay,
                AllValues = singleDisplay,
                SearchText = $"{s.Name} {s.Category} {s.DifficultyName} {s.FormattedValue}"
            };

            if (!byDifficulty.TryGetValue(s.DifficultyName, out var diffList))
            {
                diffList = new List<StatItem>(256);
                byDifficulty[s.DifficultyName] = diffList;
            }
            diffList.Add(perDiffItem);

            // Bucket into 10-difficulty slot array
            var key = (s.Category, s.Name);
            if (!grouped.TryGetValue(key, out var group))
            {
                group = (s, new StatItem?[10]);
                grouped[key] = group;
            }

            int d = s.DifficultyIndex;
            if ((uint)d < 10u)
            {
                var existing = group.Slots[d];
                if (existing == null || s.RawValue > existing.RawValue)
                {
                    group.Slots[d] = s;
                }
            }
        }

        foreach (var kvp in byDifficulty)
        {
            kvp.Value.Sort(CompareStatItems);
        }
        profile.StatsByDifficulty = byDifficulty;

        // 2. Build aggregated AllDifficultyStats (sorted once)
        var allList = new List<StatItem>(grouped.Count);
        var nonZeroBuffer = new List<DifficultyValueEntry>(10);

        foreach (var kvp in grouped)
        {
            var (sample, slots) = kvp.Value;
            var allEntries = new List<DifficultyValueEntry>(10);
            nonZeroBuffer.Clear();

            for (int d = 0; d < 10; d++)
            {
                string dName = d < DifficultyNames.Length ? DifficultyNames[d] : $"Difficulty {d}";
                var found = slots[d];
                float rVal = found?.RawValue ?? 0f;
                string fVal = found != null && !string.IsNullOrEmpty(found.FormattedValue) ? found.FormattedValue : "0";

                var entry = new DifficultyValueEntry
                {
                    DifficultyIndex = d,
                    DifficultyName = dName,
                    RawValue = rVal,
                    FormattedValue = fVal
                };
                allEntries.Add(entry);

                if (rVal > 0f)
                {
                    nonZeroBuffer.Add(entry);
                }
            }

            if (nonZeroBuffer.Count > 1)
            {
                nonZeroBuffer.Sort((a, b) => GetDifficultyRank(b.DifficultyIndex).CompareTo(GetDifficultyRank(a.DifficultyIndex)));
            }

            List<DifficultyValueEntry> displayEntries;
            if (nonZeroBuffer.Count == 0)
            {
                displayEntries = new List<DifficultyValueEntry>(1) { allEntries[6] };
            }
            else
            {
                int take = Math.Min(3, nonZeroBuffer.Count);
                displayEntries = new List<DifficultyValueEntry>(take);
                for (int t = 0; t < take; t++)
                {
                    displayEntries.Add(nonZeroBuffer[t]);
                }
            }

            DifficultyValueEntry? primary = null;
            for (int n = 0; n < nonZeroBuffer.Count; n++)
            {
                if (nonZeroBuffer[n].DifficultyIndex != 0)
                {
                    primary = nonZeroBuffer[n];
                    break;
                }
            }
            primary ??= nonZeroBuffer.Count > 0 ? nonZeroBuffer[0] : allEntries[6];

            // Build concise search index string (Name, Category, displayed & non-zero difficulty values)
            sb.Clear();
            sb.Append(sample.Name).Append(' ').Append(sample.Category).Append(' ').Append(primary.FormattedValue);
            if (nonZeroBuffer.Count == 0)
            {
                sb.Append(' ').Append(allEntries[6].DifficultyName);
            }
            else
            {
                for (int n = 0; n < nonZeroBuffer.Count; n++)
                {
                    sb.Append(' ').Append(nonZeroBuffer[n].DifficultyName).Append(' ').Append(nonZeroBuffer[n].FormattedValue);
                }
            }

            allList.Add(new StatItem
            {
                DifficultyIndex = primary.DifficultyIndex,
                DifficultyName = primary.DifficultyName,
                DifficultySummary = primary.DifficultyName,
                Category = sample.Category,
                CategorySortOrder = sample.CategorySortOrder,
                Name = sample.Name,
                RawValue = primary.RawValue,
                FormattedValue = primary.FormattedValue,
                DisplayValues = displayEntries,
                AllValues = allEntries,
                SearchText = sb.ToString()
            });
        }

        allList.Sort(CompareStatItems);
        profile.AllDifficultyStats = allList;
    }

    private static void AddDictStats(
        CharacterProfile profile,
        List<Dictionary<string, float>> diffDicts,
        string category,
        string prefixToRemove)
    {
        int catOrder = GetStatCategorySortOrder(category);
        var localizedCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (int d = 0; d < diffDicts.Count; d++)
        {
            var dict = diffDicts[d];
            string diffName = d < DifficultyNames.Length ? DifficultyNames[d] : $"Difficulty {d}";

            foreach (var kvp in dict)
            {
                if (kvp.Value == 0f && d != 0 && d != 6) continue;

                string raw = kvp.Key;
                if (!localizedCache.TryGetValue(raw, out string? loc))
                {
                    loc = ItemDatabase.Instance.Localize(raw, raw);
                    if (loc.StartsWith('$'))
                    {
                        string cleaned = raw;
                        if (!string.IsNullOrEmpty(prefixToRemove) && cleaned.StartsWith(prefixToRemove, StringComparison.Ordinal))
                        {
                            cleaned = cleaned.Substring(prefixToRemove.Length);
                        }
                        loc = FormatStatName(cleaned.Replace("$", ""));
                    }
                    loc = ItemDatabase.StripMarkupTags(loc);
                    localizedCache[raw] = loc;
                }

                profile.Stats.Add(new StatItem
                {
                    DifficultyIndex = d,
                    DifficultyName = diffName,
                    Category = category,
                    CategorySortOrder = catOrder,
                    Name = loc,
                    RawValue = kvp.Value,
                    FormattedValue = $"{kvp.Value:N0}"
                });
            }
        }
    }

    private static void PopulateCompendiumAndStations(CharacterProfile profile)
    {
        // Stations
        foreach (var kvp in profile.Compendium.KnownStations)
        {
            string raw = kvp.Key;
            string locName = ItemDatabase.Instance.Localize(raw, raw);
            if (locName.StartsWith("$")) locName = FormatStatName(raw.Replace("$piece_", "").Replace("$", ""));

            string key = raw.TrimStart('$').ToLowerInvariant();

            string rune = key switch
            {
                "piece_workbench" => "🪵",
                "piece_forge" => "🔥",
                "piece_blackforge" => "⚡",
                "piece_artisanstation" => "⚙️",
                "piece_stonecutter" => "🪨",
                "piece_meadcauldron" => "🍯",
                "piece_cauldron" => "🍲",
                "piece_preptable" => "🔪",
                "piece_magetable" => "🔮",
                "piece_upgradestation" => "✨",
                _ when key.Contains("meadcauldron") => "🍯",
                _ when key.Contains("blackforge") => "⚡",
                _ when key.Contains("upgradestation") => "✨",
                _ when key.Contains("workbench") => "🪵",
                _ when key.Contains("forge") => "🔥",
                _ when key.Contains("artisan") => "⚙️",
                _ when key.Contains("stonecutter") => "🪨",
                _ when key.Contains("cauldron") => "🍲",
                _ when key.Contains("preptable") => "🔪",
                _ when key.Contains("mage") => "🔮",
                _ when key.Contains("spinning") => "🧵",
                _ when key.Contains("fermenter") => "🍺",
                _ when key.Contains("oven") => "🍞",
                _ when key.Contains("smelter") => "⛏️",
                _ when key.Contains("kiln") => "🪵",
                _ when key.Contains("incinerator") => "⚡",
                _ => "⚒️"
            };

            int currentLevel = kvp.Value;
            int definedMaxLevel = key switch
            {
                "piece_workbench" => 5,       // Base + Chopping Block, Tanning Rack, Adze, Tool Shelf
                "piece_forge" => 7,           // Base + Bellows, Anvils, Grinding Wheel, Smith's Anvil, Cooler, Tool Rack
                "piece_cauldron" => 7,        // Base + Spice Rack, Butcher's Table, Pots & Pans, Mortar & Pestle, Rolling Pins, Smoker
                "piece_blackforge" => 6,      // Base + Cooler, Vice, Metal Cutter, Gem Cutter, Smith's Aprons
                "piece_magetable" => 5,       // Base + Rune Table, Unfading Candles, Feathery Wreath, Standing Loom
                "piece_artisanstation" => 2,  // Base + Artisan Press
                "piece_meadcauldron" => 1,    // Mead Ketill (single tier)
                "piece_preptable" => 1,       // Food Preparation Table (single tier)
                "piece_stonecutter" => 1,     // Stonecutter (single tier)
                "piece_upgradestation" => 1,  // Forge of Potential (single tier)
                _ when key.Contains("meadcauldron") => 1,
                _ when key.Contains("blackforge") => 6,
                _ when key.Contains("upgradestation") => 1,
                _ when key.Contains("workbench") => 5,
                _ when key.Contains("forge") => 7,
                _ when key.Contains("magetable") || key.Contains("mage") => 5,
                _ when key.Contains("cauldron") => 7,
                _ when key.Contains("artisan") => 2,
                _ when key.Contains("preptable") => 1,
                _ when key.Contains("stonecutter") => 1,
                _ => 1
            };

            int maxLevel = Math.Max(definedMaxLevel, currentLevel);

            var pips = new List<StationLevelPip>(maxLevel);
            for (int i = 1; i <= maxLevel; i++)
            {
                pips.Add(new StationLevelPip
                {
                    LevelNumber = i,
                    IsUnlocked = i <= currentLevel
                });
            }

            profile.UnlockedStations.Add(new CraftingStationItem
            {
                Name = locName,
                RawKey = raw,
                Level = currentLevel,
                MaxLevel = maxLevel,
                IconRune = rune,
                LevelPips = pips
            });
        }

        // Runestones and lore texts
        foreach (var kvp in profile.Compendium.KnownTexts)
        {
            string rawTitle = kvp.Key;
            string rawContent = kvp.Value;

            string locTitle = ItemDatabase.Instance.Localize(rawTitle, rawTitle);
            string locContent = ItemDatabase.Instance.Localize(rawContent, rawContent);

            // Strip Unity rich text markup: <color=...>, </color>, <b>, </b>
            locContent = ItemDatabase.StripMarkupTags(locContent);
            locTitle = ItemDatabase.StripMarkupTags(locTitle);

            if (locTitle.StartsWith("$"))
            {
                locTitle = FormatStatName(locTitle.Replace("$tutorial_", "").Replace("$lore_", "").Replace("$", ""));
            }

            string cat = "Runestones & Lore";
            if (rawTitle.Contains("tutorial", StringComparison.OrdinalIgnoreCase)) cat = "Tutorials";
            else if (rawTitle.Contains("vegvisir", StringComparison.OrdinalIgnoreCase)) cat = "Vegvisir";
            else if (rawTitle.Contains("boss", StringComparison.OrdinalIgnoreCase)) cat = "Forsaken Lore";

            profile.KnownRunestones.Add(new LoreTextItem
            {
                Title = locTitle,
                RawKey = rawTitle,
                Content = locContent,
                Category = cat,
                IconRune = cat == "Tutorials" ? "🐦" : "ᚱ"
            });
        }

        // Shown tutorials
        foreach (var t in profile.Compendium.ShownTutorials)
        {
            string loc = ItemDatabase.Instance.Localize(t, t);
            if (loc.StartsWith("$")) loc = FormatStatName(t.Replace("$tutorial_", "").Replace("$", ""));
            profile.KnownTutorials.Add(new LoreTextItem
            {
                Title = loc,
                RawKey = t,
                Category = "Tutorials",
                IconRune = "🐦"
            });
        }
    }

    private static (List<MapPinRecord> Pins, WorldMapData? MapData) ParseWorldMap(byte[] mapBytes)
    {
        var pins = new List<MapPinRecord>();
        WorldMapData? mapData = null;
        if (mapBytes == null || mapBytes.Length < 8) return (pins, mapData);

        try
        {
            using var mp = new ZPackage(mapBytes);
            int mapVer = mp.ReadInt();

            byte[] decompressed;
            if (mapVer >= 7) // Compressed
            {
                int compLen = mp.ReadInt();
                if (compLen <= 0 || compLen > mp.Length - mp.Position) return (pins, mapData);

                byte[] compData = mp.ReadBytes(compLen);

                using var msIn = new MemoryStream(compData);
                using var gz = new GZipStream(msIn, CompressionMode.Decompress);
                using var msOut = new MemoryStream();
                gz.CopyTo(msOut);
                decompressed = msOut.ToArray();
            }
            else
            {
                decompressed = mp.ReadBytes((int)(mp.Length - mp.Position));
            }

            using var zp = new ZPackage(decompressed);
            int texSize = zp.ReadInt();
            if (texSize <= 0 || texSize > 8192) return (pins, mapData);

            int cellCount = texSize * texSize;
            byte[] rawExplored;
            byte[] rawExploredOthers = [];

            if (mapVer >= 5) // NewExplore
            {
                rawExplored = zp.ReadBytes(cellCount);
                rawExploredOthers = zp.ReadBytes(cellCount);
            }
            else
            {
                rawExplored = zp.ReadBytes(cellCount);
            }

            // Calculate exploration coverage within the playable world disc
            float center = texSize / 2f;
            const float worldRadius = 10500f;
            const float pixelSize = 12f;
            const float maxRadiusPx = worldRadius / pixelSize; // 875 pixels
            const float maxRadiusSq = maxRadiusPx * maxRadiusPx;

            int playableCells = 0;
            int ownCount = 0;
            int othersOnlyCount = 0;

            for (int y = 0; y < texSize; y++)
            {
                float dy = y - center;
                float dy2 = dy * dy;
                if (dy2 > maxRadiusSq) continue;

                int rowOffset = y * texSize;
                for (int x = 0; x < texSize; x++)
                {
                    float dx = x - center;
                    if (dx * dx + dy2 <= maxRadiusSq)
                    {
                        playableCells++;
                        int idx = rowOffset + x;
                        if (rawExplored[idx] != 0)
                        {
                            ownCount++;
                        }
                        else if (rawExploredOthers.Length > idx && rawExploredOthers[idx] != 0)
                        {
                            othersOnlyCount++;
                        }
                    }
                }
            }

            mapData = new WorldMapData
            {
                Version = mapVer,
                TextureSize = texSize,
                Explored = rawExplored,
                ExploredOthers = rawExploredOthers,
                OwnExploredCount = ownCount,
                OthersExploredCount = othersOnlyCount,
                TotalPlayableCells = playableCells
            };

            // Pins section
            if (mapVer >= 2 && zp.HasMoreBytes)
            {
                int pinCount = zp.ReadInt();
                for (int i = 0; i < pinCount && zp.HasMoreBytes; i++)
                {
                    string text = zp.ReadString();
                    var pos = zp.ReadVector3();
                    int pinType = zp.ReadInt();
                    bool isChecked = mapVer >= 3 && zp.ReadBool();
                    long ownerID = mapVer >= 6 ? zp.ReadLong() : 0;
                    string author = mapVer >= 8 ? zp.ReadString() : "";

                    string typeName = GetPinTypeName(pinType);
                    string iconRune = GetPinIconRune(pinType);

                    string displayName = text;
                    if (text.StartsWith("$hud_mapday", StringComparison.OrdinalIgnoreCase))
                    {
                        string dayNum = text.Replace("$hud_mapday", "").Trim();
                        displayName = $"Day {dayNum} Death";
                    }
                    else if (text.StartsWith("$"))
                    {
                        displayName = ItemDatabase.Instance.Localize(text, text);
                        if (displayName.StartsWith("$")) displayName = FormatStatName(text.Replace("$enemy_", "").Replace("$piece_", "").Replace("$", ""));
                    }
                    else if (string.IsNullOrWhiteSpace(displayName))
                    {
                        displayName = typeName;
                    }

                    pins.Add(new MapPinRecord
                    {
                        RawName = text,
                        DisplayName = displayName,
                        PinType = pinType,
                        TypeName = typeName,
                        IconRune = iconRune,
                        Position = pos,
                        IsChecked = isChecked,
                        OwnerId = ownerID,
                        Author = author
                    });
                }
            }
        }
        catch
        {
            // Ignore corrupted or unreadable pin data
        }

        return (pins, mapData);
    }

    private static string GetPinTypeName(int type) => type switch
    {
        0 => "Campfire",
        1 => "Base / House",
        2 => "Point of Interest",
        3 => "Portal",
        4 => "Death / Tombstone",
        5 => "Bed",
        6 => "Rune Marker",
        7 => "Shout",
        9 => "Boss Altar",
        10 => "Player",
        11 => "Raid Event",
        12 => "Ping",
        14 => "Hildir Crypt",
        15 => "Hildir Cave",
        16 => "Hildir Tower",
        17 => "Memorial",
        _ => $"Marker ({type})"
    };

    private static string GetPinIconRune(int type) => type switch
    {
        0 => "🔥",
        1 => "🏠",
        2 => "⚓",
        3 => "🌀",
        4 => "💀",
        5 => "🛏️",
        6 => "ᚱ",
        7 => "📢",
        9 => "👑",
        10 => "👤",
        11 => "⚔️",
        12 => "📍",
        14 or 15 or 16 => "🗝️",
        17 => "🪦",
        _ => "📍"
    };

    private static bool IsTreeDeathStat(string stat) => stat is
        "TreeFir" or "TreeOak" or "TreePine" or "TreeAshlands" or "TreeYggdrasilShoot" or
        "TreeSwamp" or "TreeBeech" or "TreeBirch" or "TreeSnowFir" or "TreeSnowPine";

    private static string CategorizeStat(string stat)
    {
        if (stat.Contains("Kill") || stat.Contains("Hit") || stat.Contains("Boss") || stat.Contains("Arrow")) return "Combat";
        if (stat.Contains("Death") || IsTreeDeathStat(stat)) return "Mortality";
        if (stat.Contains("Distance") || stat.Contains("Explore") || stat.Contains("Time") || stat.Contains("World") || stat.Contains("Sleep")) return "Exploration & Travel";
        if (stat.Contains("Craft") || stat.Contains("Upgrade") || stat.Contains("Build") || stat.Contains("Pieces")) return "Crafting & Building";
        if (stat.Contains("Harvest") || stat.Contains("Tree") || stat.Contains("Mine") || stat.Contains("Log") || stat.Contains("Fish") || stat.Contains("Food") || stat.Contains("Bees")) return "Gathering & Agriculture";
        return "General";
    }

    private static string FormatStatName(string stat)
    {
        if (string.IsNullOrEmpty(stat)) return string.Empty;
        switch (stat)
        {
            case "TreeFir": return "Death By Tree: Fir";
            case "TreeOak": return "Death By Tree: Oak";
            case "TreePine": return "Death By Tree: Pine";
            case "TreeAshlands": return "Death By Tree: Scorched (Ashlands)";
            case "TreeYggdrasilShoot": return "Death By Tree: Yggdrasil Shoot";
            case "TreeSwamp": return "Death By Tree: Ancient (Swamp)";
            case "TreeBeech": return "Death By Tree: Beech";
            case "TreeBirch": return "Death By Tree: Birch";
            case "TreeSnowFir": return "Death By Tree: Snow Fir (Timber)";
            case "TreeSnowPine": return "Death By Tree: Snow Pine (Timber)";
            case "DeathByIncinerator": return "Death By Obliterator";
            case "DeathByStalagtite": return "Death By Falling Stalactite";
        }
        string cleaned = ItemDatabase.StripMarkupTags(stat);
        return PascalCaseWordSplitRegex().Replace(cleaned, " $1");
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

    public static string GetSkillCategory(int id) => id switch
    {
        1 or 2 or 3 or 4 or 5 or 7 or 8 or 11 or 14 => "Weapons & Combat",
        9 or 10 => "Magic",
        6 or 108 => "Defense & Tactics",
        12 or 13 or 104 => "Tools & Gathering",
        100 or 101 or 102 or 103 or 110 => "Movement & Survival",
        105 or 106 or 107 => "Crafting & Homestead",
        _ => "General"
    };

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

