using System;
using System.Collections.Generic;

namespace ValheimCharacterApp.Models;

public sealed class CharacterProfile
{
    public string FilePath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime LastFileModified { get; set; }

    // Save File Metadata
    public int SaveVersion { get; set; }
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

    // Sub-data collections
    public List<InventoryItem> Inventory { get; set; } = new();
    public List<SkillItem> Skills { get; set; } = new();
    public List<StatItem> Stats { get; set; } = new();
    public List<StatItem> AllDifficultyStats { get; set; } = new();
    public Dictionary<string, List<StatItem>> StatsByDifficulty { get; set; } = new(StringComparer.OrdinalIgnoreCase);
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
