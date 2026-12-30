using System;
using System.Collections.Generic;

namespace ValheimCharacterApp.Models;

public sealed class DifficultyStatSet
{
    public int DifficultyIndex { get; init; }
    public string DifficultyName { get; init; } = string.Empty;
    public float[] Stats { get; init; } = Array.Empty<float>();
    public Dictionary<string, float> KnownWorlds { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> KnownWorldKeys { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> EnemyKillsTotal { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> EnemyKillsUnarmed { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> EnemyKillsMagic { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> EnemyKillsRanged { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> EnemyKillsMelee { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> ItemsPickedUp { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> ItemsCrafted { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> PickablesHarvested { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> FoodsEaten { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> PiecesBuilt { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class CharacterProfile
{
    public string FilePath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime LastFileModified { get; set; }

    // Save File Metadata
    public int SaveVersion { get; set; }
    public int PlayerDataVersion { get; set; }
    public string Name { get; set; } = string.Empty;
    public long PlayerId { get; set; }
    public string StartSeed { get; set; } = string.Empty;
    public bool UsedCheats { get; set; }
    public DateTime DateCreated { get; set; }
    public bool FirstSpawn { get; set; }

    // Vitals
    public float CurrentHealth { get; set; } = 25f;
    public float MaxHealth { get; set; } = 25f;
    public float CurrentStamina { get; set; } = 50f;
    public float MaxStamina { get; set; } = 50f;
    public float CurrentEitr { get; set; }
    public float MaxEitr { get; set; }

    public float TimeSinceDeath { get; set; }
    public string GuardianPower { get; set; } = string.Empty;
    public string GuardianPowerDisplayName { get; set; } = string.Empty;
    public float GuardianPowerCooldown { get; set; }

    // Appearance
    public string Beard { get; set; } = string.Empty;
    public string Hair { get; set; } = string.Empty;
    public (float R, float G, float B) SkinColor { get; set; }
    public (float R, float G, float B) HairColor { get; set; }
    public int PlayerModel { get; set; }

    // Trailing PlayerData (v33 / v34+)
    public byte[] BuildMenuState { get; set; } = Array.Empty<byte>();
    public Dictionary<int, int> PseudoDropCounters { get; set; } = new();
    public Dictionary<int, int> ItemUpgradeSeeds { get; set; } = new();

    // Per-difficulty sets (0=Raw, 1=Any, ..., 6=Default, 7=Hard, 8=VeryHard, 9=Hardcore)
    public List<DifficultyStatSet> DifficultySets { get; set; } = new();

    // Sub-data collections
    public List<InventoryItem> Inventory { get; set; } = new();
    public int InventoryWidth { get; set; } = 8;
    public int InventoryHeight { get; set; } = 4;
    public bool HasWiderPockets { get; set; }
    public bool HasDeeperPockets { get; set; }
    public int TotalInventorySlots => InventoryWidth * InventoryHeight;
    public List<SkillItem> Skills { get; set; } = new();
    public List<StatItem> Stats { get; set; } = new();
    public List<StatItem> AllDifficultyStats { get; set; } = new();
    public Dictionary<string, List<StatItem>> StatsByDifficulty { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> KnownWorldPlayTimes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<DropCounterItem> DropCounters { get; set; } = new();
    public List<DropCounterItem> GroupedDropCounters { get; set; } = new();
    public List<AchievementItem> Achievements { get; set; } = new();
    public List<FoodBuff> ActiveFoods { get; set; } = new();
    public List<WorldRecord> Worlds { get; set; } = new();
    public CompendiumData Compendium { get; set; } = new();
    public List<CraftingStationItem> UnlockedStations { get; set; } = new();
    public List<LoreTextItem> KnownRunestones { get; set; } = new();
    public List<LoreTextItem> KnownTutorials { get; set; } = new();
    public Dictionary<string, string> CustomPlayerData { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> EnemyKillsByType { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> ItemPickups { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> ItemsCrafted { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> PickablesHarvested { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> FoodsConsumed { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> PiecesPlaced { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, float> KnownWorldKeys { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // Drop Counter Summary Helpers
    public int ActiveDropCountersCount => PseudoDropCounters.Count;
    public int GuaranteedNextKillDropsCount { get; set; }
    public int UnknownDropCountersCount { get; set; }
    public bool SupportsDropCounters => PlayerDataVersion >= 34;
    public bool HasNoPseudoDropsWorldKey => KnownWorldKeys.ContainsKey("nopseudodrops");

    // Summary Helpers
    public int TotalKills { get; set; }
    public int TotalDeaths { get; set; }
    public float TotalHoursPlayed { get; set; }
    public int TotalDaysSurvived { get; set; }
    public int CurrentDaysSurvived { get; set; }
    public int CurrentDaysAlive => Math.Max(CurrentDaysSurvived, (int)(TimeSinceDeath / 1200f));
    public float CurrentDaysAliveFloat => Math.Max((float)CurrentDaysSurvived, TimeSinceDeath / 1200f);
    public string CurrentDaysAliveDisplay => CurrentDaysAlive == 1 ? "1 day" : $"{CurrentDaysAlive} days";
    public string DaysAliveTooltip
    {
        get
        {
            if (TimeSinceDeath <= 0 && CurrentDaysSurvived <= 0)
                return "Died recently (0 days alive)";

            if (TimeSinceDeath > 0)
            {
                var span = TimeSpan.FromSeconds(TimeSinceDeath);
                string timeStr = span.TotalHours >= 1
                    ? $"{(int)span.TotalHours}h {span.Minutes}m"
                    : $"{span.Minutes}m {span.Seconds}s";

                return $"Alive for {timeStr} ({CurrentDaysAliveFloat:0.#} Valheim days) since last death";
            }

            return $"Alive for {CurrentDaysSurvived} {(CurrentDaysSurvived == 1 ? "day" : "days")} since last death";
        }
    }
    public int TotalItemsCrafted { get; set; }
    public int TotalStructuresBuilt { get; set; }

    public string HealthDisplay => $"{CurrentHealth:0} / {MaxHealth:0}";
    public string StaminaDisplay => $"{CurrentStamina:0} / {MaxStamina:0}";
    public bool HasEitr => MaxEitr > 0;
    public string EitrDisplay => MaxEitr > 0 ? $"{CurrentEitr:0} / {MaxEitr:0}" : "None";
    public string CheatsDisplay => UsedCheats ? "⚠ Yes (Cheats used)" : "✓ Clean (No cheats)";
    public string CheatsBrush => UsedCheats ? "#f87171" : "#4ade80";
    public string FileSizeDisplay => $"{FileSizeBytes / 1024.0:0.0} KB";
}
