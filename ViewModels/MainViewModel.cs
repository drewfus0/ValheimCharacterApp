using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ValheimCharacterApp.Models;
using ValheimCharacterApp.Services;

namespace ValheimCharacterApp.ViewModels;

public sealed partial class MainViewModel : ViewModelBase, IDisposable
{
    [ObservableProperty]
    private string _windowTitle = "Valheim Character Vault";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private string? _errorMessage;

    // Character File Discovery & Fuzzy Search
    private readonly List<CharacterFileService.CharacterFileEntry> _allCharacterFiles = new();

    public ObservableCollection<CharacterFileService.CharacterFileEntry> FilteredCharacterFiles { get; } = new();

    [ObservableProperty]
    private CharacterFileService.CharacterFileEntry? _selectedFile;

    [ObservableProperty]
    private string _characterSearchText = string.Empty;

    // File Monitoring
    private FileSystemWatcher? _fileWatcher;
    private System.Threading.Timer? _debounceTimer;

    [ObservableProperty]
    private bool _isAutoReloadEnabled = true;

    [ObservableProperty]
    private string _lastAutoReloadNotice = string.Empty;

    // Profile & Tab Navigation
    [ObservableProperty]
    private CharacterProfile? _profile;

    partial void OnProfileChanged(CharacterProfile? value)
    {
        UpdateAllViews();
    }

    [ObservableProperty]
    private int _selectedTabIndex;

    // Equipment & Inventory State
    [ObservableProperty]
    private string _itemSearchText = string.Empty;

    [ObservableProperty]
    private string _selectedItemCategory = "All";

    [ObservableProperty]
    private InventoryItem? _selectedItem;

    [ObservableProperty]
    private bool _isGridView = true;

    public ObservableCollection<InventorySlotViewModel> InventoryGridSlots { get; } = new();
    public ObservableCollection<InventoryItem> FilteredInventory { get; } = new();
    public ObservableCollection<InventoryItem> HotbarItems { get; } = new();

    // Equipment Paper-Doll Slots
    [ObservableProperty] private InventoryItem? _equippedHelmet;
    [ObservableProperty] private InventoryItem? _equippedChest;
    [ObservableProperty] private InventoryItem? _equippedLegs;
    [ObservableProperty] private InventoryItem? _equippedCape;
    [ObservableProperty] private InventoryItem? _equippedUtility;

    // Skills State
    [ObservableProperty]
    private string _skillSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedSkillCategory = "All";

    public ObservableCollection<SkillItem> FilteredSkills { get; } = new();

    public string SkillsSummary => Profile?.Skills.Count > 0
        ? $"{FilteredSkills.Count} skills shown • Scale: 0–100"
        : "0 skills trained";

    // Statistics State
    [ObservableProperty]
    private string _statSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedStatDifficulty = "All";

    [ObservableProperty]
    private string _selectedStatCategory = "All";

    public ObservableCollection<StatItem> FilteredStats { get; } = new();

    // Achievements State
    [ObservableProperty]
    private string _achievementSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedAchievementFilter = "All";

    [ObservableProperty]
    private string _selectedAchievementStatus = "All";

    [ObservableProperty]
    private bool _showHiddenAchievements;

    public ObservableCollection<AchievementItem> FilteredAchievements { get; } = new();

    [ObservableProperty]
    private string _achievementSummary = string.Empty;

    // Compendium & Stations
    [ObservableProperty]
    private string _compendiumSearchQuery = string.Empty;

    public ObservableCollection<CraftingStationItem> UnlockedStations { get; } = new();
    public ObservableCollection<LoreTextItem> FilteredRunestones { get; } = new();
    public ObservableCollection<LoreTextItem> FilteredTutorials { get; } = new();

    // Visited Worlds & Map Markers
    public ObservableCollection<WorldRecord> Worlds { get; } = new();

    [ObservableProperty]
    private WorldRecord? _selectedWorld;

    [ObservableProperty]
    private string _pinSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedPinTypeFilter = "All";

    [ObservableProperty]
    private string _selectedPinReferencePoint = "Player Logout Location";

    public List<string> PinReferencePoints { get; } = new()
    {
        "Player Logout Location", "Player Bed / Spawn Point", "World Origin (0,0,0)"
    };

    [ObservableProperty]
    private string _selectedPinSort = "Distance: Closest First";

    public List<string> PinSortOptions { get; } = new()
    {
        "Distance: Closest First", "Distance: Farthest First", "Name (A - Z)", "Type", "Checked Status", "Creator (My Pins First)"
    };

    public ObservableCollection<MapPinRecord> FilteredWorldPins { get; } = new();

    // Food Buffs
    public ObservableCollection<FoodBuff> ActiveFoods { get; } = new();

    // Filter Options
    public List<string> ItemCategories { get; } = new()
    {
        "All", "Weapon", "Armor", "Tool", "Consumable", "Utility", "Material", "Trophy", "Misc"
    };

    public List<string> SkillCategories { get; } = new()
    {
        "All", "Weapons & Combat", "Magic", "Defense & Tactics", "Tools & Gathering", "Movement & Survival", "Crafting & Homestead"
    };

    public List<string> StatDifficulties { get; } = new()
    {
        "All", "Default", "Raw (All)", "Any", "Casual", "Easy", "Very Easy", "Hard", "Very Hard", "Hardcore", "Hammer"
    };

    public List<string> StatCategories { get; } = new()
    {
        "All", "Items Crafted", "Harvested & Foraged", "Building Pieces", "Food Consumed", "Enemy Kills", "Items Picked Up", "Combat", "Mortality", "Exploration & Travel", "Crafting & Building", "Gathering & Agriculture", "General"
    };

    public List<string> AchievementStatusFilters { get; } = new()
    {
        "All", "In Progress", "Completed"
    };

    public List<string> AchievementFilters { get; } = new()
    {
        "All", "Bosses & Biomes", "Survival & Combat", "Building & Crafting", "Exploration & Travel", "Mortality", "Milestone", "Hidden / Secret", "Meadows", "Black Forest", "Swamp", "Mountains", "Plains", "Mistlands", "Ashlands", "Ocean & World"
    };

    public List<string> PinTypeFilters { get; } = new()
    {
        "All", "Portal", "Base / House", "Death / Tombstone", "Boss Altar", "Point of Interest", "Campfire", "Rune Marker"
    };

    public MainViewModel()
    {
        // Pre-populate 40 grid slots (8 columns x 5 rows)
        for (int i = 0; i < 40; i++)
        {
            InventoryGridSlots.Add(new InventorySlotViewModel
            {
                SlotIndex = i,
                GridX = i % 8,
                GridY = i / 8,
                OnSelected = SelectSlot
            });
        }

        RefreshCharacterList();
    }

    [RelayCommand]
    public void RefreshCharacterList()
    {
        IsLoading = true;
        StatusMessage = "Discovering character save files...";
        ErrorMessage = null;

        try
        {
            var files = CharacterFileService.DiscoverCharacterFiles();
            _allCharacterFiles.Clear();
            _allCharacterFiles.AddRange(files);

            FilterCharacterFiles();

            if (FilteredCharacterFiles.Count > 0)
            {
                var primary = FilteredCharacterFiles.FirstOrDefault(f => !f.Name.Contains("_backup", StringComparison.OrdinalIgnoreCase))
                              ?? FilteredCharacterFiles.First();
                SelectedFile = primary;
            }
            else
            {
                StatusMessage = "No Valheim character save files (.fch) found in default paths.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error scanning for save files: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnCharacterSearchTextChanged(string value)
    {
        FilterCharacterFiles();
    }

    private void FilterCharacterFiles()
    {
        string query = RemoveDiacritics(CharacterSearchText.Trim());
        FilteredCharacterFiles.Clear();

        var matches = string.IsNullOrEmpty(query)
            ? _allCharacterFiles
            : _allCharacterFiles.Where(f =>
                RemoveDiacritics(f.Name).Contains(query, StringComparison.OrdinalIgnoreCase) ||
                RemoveDiacritics(f.Path).Contains(query, StringComparison.OrdinalIgnoreCase));

        foreach (var file in matches)
        {
            FilteredCharacterFiles.Add(file);
        }

        if (SelectedFile != null && !FilteredCharacterFiles.Contains(SelectedFile))
        {
            SelectedFile = FilteredCharacterFiles.FirstOrDefault();
        }
    }

    partial void OnSelectedFileChanged(CharacterFileService.CharacterFileEntry? value)
    {
        if (value != null)
        {
            SetupFileWatcher(value.Path);
            LoadCharacterFile(value.Path);
        }
        else
        {
            TeardownFileWatcher();
        }
    }

    private void SetupFileWatcher(string filePath)
    {
        try
        {
            TeardownFileWatcher();
            string? dir = Path.GetDirectoryName(filePath);
            string fileName = Path.GetFileName(filePath);

            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;

            _fileWatcher = new FileSystemWatcher(dir, fileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime,
                EnableRaisingEvents = IsAutoReloadEnabled
            };

            _fileWatcher.Changed += OnMonitoredFileChanged;
            _fileWatcher.Created += OnMonitoredFileChanged;
        }
        catch
        {
            // Ignore watcher failure on restricted systems
        }
    }

    private void TeardownFileWatcher()
    {
        if (_fileWatcher != null)
        {
            _fileWatcher.EnableRaisingEvents = false;
            _fileWatcher.Changed -= OnMonitoredFileChanged;
            _fileWatcher.Created -= OnMonitoredFileChanged;
            _fileWatcher.Dispose();
            _fileWatcher = null;
        }
    }

    private void OnMonitoredFileChanged(object sender, FileSystemEventArgs e)
    {
        if (!IsAutoReloadEnabled || SelectedFile == null) return;

        // Debounce by 600ms to allow Valheim to finish file flush
        _debounceTimer?.Dispose();
        _debounceTimer = new System.Threading.Timer(_ =>
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (SelectedFile != null && File.Exists(SelectedFile.Path))
                {
                    LastAutoReloadNotice = $"⚡ Auto-synced at {DateTime.Now:HH:mm:ss}";
                    LoadCharacterFile(SelectedFile.Path);
                }
            });
        }, null, 600, Timeout.Infinite);
    }

    partial void OnIsAutoReloadEnabledChanged(bool value)
    {
        if (_fileWatcher != null)
        {
            _fileWatcher.EnableRaisingEvents = value;
        }
    }

    [RelayCommand]
    public void ReloadCurrentFile()
    {
        if (SelectedFile != null)
        {
            LoadCharacterFile(SelectedFile.Path);
        }
        else
        {
            RefreshCharacterList();
        }
    }

    public void LoadCharacterFile(string filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;

        IsLoading = true;
        StatusMessage = $"Loading {Path.GetFileName(filePath)}...";
        ErrorMessage = null;

        Task.Run(() =>
        {
            try
            {
                var profile = FchParser.Parse(filePath);
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    Profile = profile;
                    WindowTitle = $"Valheim Vault — {profile.Name} ({profile.FileName})";
                    StatusMessage = $"Loaded {profile.Name} ({profile.FileSizeDisplay}) successfully.";
                    IsLoading = false;
                });
            }
            catch (Exception ex)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    ErrorMessage = $"Failed to parse {Path.GetFileName(filePath)}: {ex.Message}";
                    StatusMessage = "Error loading save file.";
                    IsLoading = false;
                });
            }
        });
    }

    public void UpdateAllViews()
    {
        if (Profile == null) return;
        _cachedAllDifficultyStats = null;

        // Active Foods
        ActiveFoods.Clear();
        foreach (var food in Profile.ActiveFoods) ActiveFoods.Add(food);

        // Visited Worlds
        Worlds.Clear();
        foreach (var w in Profile.Worlds) Worlds.Add(w);
        SelectedWorld = Worlds.FirstOrDefault();

        // Stations
        UnlockedStations.Clear();
        foreach (var st in Profile.UnlockedStations) UnlockedStations.Add(st);

        // Paper-doll equipped slots
        EquippedHelmet = Profile.Inventory.FirstOrDefault(i => i.IsEquipped && i.PrefabName.Contains("Helmet", StringComparison.OrdinalIgnoreCase));
        EquippedChest = Profile.Inventory.FirstOrDefault(i => i.IsEquipped && (i.PrefabName.Contains("Chest", StringComparison.OrdinalIgnoreCase) || i.PrefabName.Contains("Cuirass", StringComparison.OrdinalIgnoreCase) || i.PrefabName.Contains("Armor", StringComparison.OrdinalIgnoreCase) && !i.PrefabName.Contains("Legs", StringComparison.OrdinalIgnoreCase)));
        EquippedLegs = Profile.Inventory.FirstOrDefault(i => i.IsEquipped && (i.PrefabName.Contains("Legs", StringComparison.OrdinalIgnoreCase) || i.PrefabName.Contains("Greaves", StringComparison.OrdinalIgnoreCase) || i.PrefabName.Contains("Pants", StringComparison.OrdinalIgnoreCase)));
        EquippedCape = Profile.Inventory.FirstOrDefault(i => i.IsEquipped && i.PrefabName.Contains("Cape", StringComparison.OrdinalIgnoreCase));
        EquippedUtility = Profile.Inventory.FirstOrDefault(i => i.IsEquipped && (i.PrefabName.Contains("Belt", StringComparison.OrdinalIgnoreCase) || i.PrefabName.Contains("Wishbone", StringComparison.OrdinalIgnoreCase) || i.PrefabName.Contains("Demister", StringComparison.OrdinalIgnoreCase) || i.PrefabName.Contains("Trinket", StringComparison.OrdinalIgnoreCase)));

        // Hotbar (slots 1 to 8, GridY == 0)
        HotbarItems.Clear();
        for (int x = 0; x < 8; x++)
        {
            var item = Profile.Inventory.FirstOrDefault(i => i.GridX == x && i.GridY == 0);
            if (item != null) HotbarItems.Add(item);
        }

        // Update 8x5 Inventory Grid Slots
        for (int i = 0; i < InventoryGridSlots.Count; i++)
        {
            var slot = InventoryGridSlots[i];
            var match = Profile.Inventory.FirstOrDefault(inv => inv.GridX == slot.GridX && inv.GridY == slot.GridY);
            slot.Item = match;
            slot.IsSelected = match != null && match == SelectedItem;
        }

        FilterInventory();
        FilterSkills();
        FilterStats();
        FilterAchievements();
        FilterCompendium();
        FilterWorldPins();
    }

    [RelayCommand]
    public void SelectSlot(InventorySlotViewModel slot)
    {
        foreach (var s in InventoryGridSlots) s.IsSelected = false;
        slot.IsSelected = true;

        if (slot.Item != null)
        {
            SelectedItem = slot.Item;
        }
    }

    [RelayCommand]
    public void ToggleInventoryView()
    {
        IsGridView = !IsGridView;
    }

    // Filters Reactivity
    partial void OnItemSearchTextChanged(string value) => FilterInventory();
    partial void OnSelectedItemCategoryChanged(string value) => FilterInventory();

    partial void OnSkillSearchQueryChanged(string value) => FilterSkills();
    partial void OnSelectedSkillCategoryChanged(string value) => FilterSkills();

    partial void OnStatSearchQueryChanged(string value) => FilterStats();
    partial void OnSelectedStatDifficultyChanged(string value) => FilterStats();
    partial void OnSelectedStatCategoryChanged(string value) => FilterStats();

    partial void OnAchievementSearchQueryChanged(string value) => FilterAchievements();
    partial void OnSelectedAchievementFilterChanged(string value) => FilterAchievements();
    partial void OnSelectedAchievementStatusChanged(string value) => FilterAchievements();
    partial void OnShowHiddenAchievementsChanged(bool value) => FilterAchievements();

    partial void OnCompendiumSearchQueryChanged(string value) => FilterCompendium();

    partial void OnSelectedWorldChanged(WorldRecord? value) => FilterWorldPins();
    partial void OnPinSearchQueryChanged(string value) => FilterWorldPins();
    partial void OnSelectedPinTypeFilterChanged(string value) => FilterWorldPins();
    partial void OnSelectedPinReferencePointChanged(string value) => FilterWorldPins();
    partial void OnSelectedPinSortChanged(string value) => FilterWorldPins();

    private void FilterInventory()
    {
        if (Profile == null) return;
        FilteredInventory.Clear();

        string query = ItemSearchText.Trim();
        var items = Profile.Inventory.AsEnumerable();

        if (SelectedItemCategory != "All")
        {
            items = items.Where(i => i.Category.Equals(SelectedItemCategory, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrEmpty(query))
        {
            items = items.Where(i =>
                i.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.PrefabName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.CrafterName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.Description.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var item in items.OrderBy(i => i.GridY).ThenBy(i => i.GridX))
        {
            FilteredInventory.Add(item);
        }

        if (SelectedItem == null && FilteredInventory.Count > 0)
        {
            SelectedItem = FilteredInventory[0];
        }
    }

    private static int GetSkillCategorySortOrder(string cat) => cat switch
    {
        "Weapons & Combat" => 1,
        "Magic" => 2,
        "Defense & Tactics" => 3,
        "Tools & Gathering" => 4,
        "Movement & Survival" => 5,
        "Crafting & Homestead" => 6,
        _ => 7
    };

    private static int GetStatCategorySortOrder(string cat) => cat switch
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

    private void FilterSkills()
    {
        if (Profile == null) return;
        FilteredSkills.Clear();

        string query = SkillSearchQuery.Trim();
        var skills = Profile.Skills.AsEnumerable();

        if (SelectedSkillCategory != "All")
        {
            skills = skills.Where(s => s.Category.Equals(SelectedSkillCategory, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrEmpty(query))
        {
            skills = skills.Where(s => s.SkillName.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        // Group by category sort order, then by level descending
        foreach (var s in skills.OrderBy(s => GetSkillCategorySortOrder(s.Category)).ThenByDescending(s => s.Level))
        {
            FilteredSkills.Add(s);
        }

        OnPropertyChanged(nameof(SkillsSummary));
    }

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

    private List<StatItem>? _cachedAllDifficultyStats;

    private List<StatItem> BuildAllDifficultyStats(List<StatItem> rawStats)
    {
        return rawStats
            .GroupBy(s => (s.Category, s.Name))
            .Select(g =>
            {
                var sample = g.First();

                // Build complete list of all 10 difficulty values
                var allEntries = new List<DifficultyValueEntry>();
                for (int d = 0; d < 10; d++)
                {
                    string dName = d < FchParser.DifficultyNames.Length ? FchParser.DifficultyNames[d] : $"Difficulty {d}";
                    var found = g.FirstOrDefault(item => item.DifficultyIndex == d);
                    float rVal = found?.RawValue ?? 0f;
                    string fVal = found != null && !string.IsNullOrEmpty(found.FormattedValue) ? found.FormattedValue : "0";
                    allEntries.Add(new DifficultyValueEntry
                    {
                        DifficultyIndex = d,
                        DifficultyName = dName,
                        RawValue = rVal,
                        FormattedValue = fVal
                    });
                }

                // Non-zero entries ordered by highest gameplay difficulty rank first
                var nonZero = allEntries.Where(e => e.RawValue > 0)
                    .OrderByDescending(e => GetDifficultyRank(e.DifficultyIndex))
                    .ToList();

                // Top 3 entries to show directly on the card
                List<DifficultyValueEntry> displayEntries;
                if (nonZero.Count == 0)
                {
                    var def = allEntries.FirstOrDefault(e => e.DifficultyIndex == 6) ?? allEntries[0];
                    displayEntries = new List<DifficultyValueEntry> { def };
                }
                else
                {
                    displayEntries = nonZero.Take(3).ToList();
                }

                // Tooltip showing all 10 values
                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"All 10 Difficulty Values for {sample.Name} ({sample.Category}):");
                foreach (var entry in allEntries)
                {
                    sb.AppendLine($"• {entry.DifficultyName}: {entry.FormattedValue}");
                }

                var primary = nonZero.FirstOrDefault(e => e.DifficultyIndex != 0) ?? nonZero.FirstOrDefault() ?? allEntries[6];

                return new StatItem
                {
                    DifficultyIndex = primary.DifficultyIndex,
                    DifficultyName = primary.DifficultyName,
                    DifficultySummary = primary.DifficultyName,
                    Category = sample.Category,
                    Name = sample.Name,
                    RawValue = primary.RawValue,
                    FormattedValue = primary.FormattedValue,
                    DisplayValues = displayEntries,
                    AllValues = allEntries,
                    AllValuesTooltipText = sb.ToString().TrimEnd()
                };
            })
            .ToList();
    }

    private void FilterStats()
    {
        if (Profile == null) return;
        FilteredStats.Clear();

        string query = StatSearchQuery.Trim();
        IEnumerable<StatItem> itemsToDisplay;

        if (SelectedStatDifficulty == "All")
        {
            _cachedAllDifficultyStats ??= BuildAllDifficultyStats(Profile.Stats);
            var items = _cachedAllDifficultyStats.AsEnumerable();

            if (SelectedStatCategory != "All")
            {
                items = items.Where(s => s.Category.Equals(SelectedStatCategory, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(query))
            {
                items = items.Where(s =>
                    s.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    s.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    s.FormattedValue.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    s.AllValuesTooltipText.Contains(query, StringComparison.OrdinalIgnoreCase));
            }

            itemsToDisplay = items;
        }
        else
        {
            var items = Profile.Stats
                .Where(s => s.DifficultyName.Equals(SelectedStatDifficulty, StringComparison.OrdinalIgnoreCase));

            if (SelectedStatCategory != "All")
            {
                items = items.Where(s => s.Category.Equals(SelectedStatCategory, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(query))
            {
                items = items.Where(s =>
                    s.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    s.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    s.FormattedValue.Contains(query, StringComparison.OrdinalIgnoreCase));
            }

            itemsToDisplay = items.Select(s =>
            {
                s.DisplayValues = new List<DifficultyValueEntry>
                {
                    new DifficultyValueEntry
                    {
                        DifficultyIndex = s.DifficultyIndex,
                        DifficultyName = s.DifficultyName,
                        RawValue = s.RawValue,
                        FormattedValue = s.FormattedValue
                    }
                };
                s.AllValues = s.DisplayValues;
                s.AllValuesTooltipText = $"{s.Name} ({s.Category})\n{s.DifficultyName}: {s.FormattedValue}";
                return s;
            });
        }

        // Group by category sort order, then by name
        foreach (var st in itemsToDisplay.OrderBy(s => GetStatCategorySortOrder(s.Category)).ThenBy(s => s.Name))
        {
            FilteredStats.Add(st);
        }
    }


    private void FilterAchievements()
    {
        if (Profile == null) return;
        FilteredAchievements.Clear();

        string query = AchievementSearchQuery.Trim();
        var achs = Profile.Achievements.AsEnumerable();

        if (SelectedAchievementStatus == "Completed")
        {
            achs = achs.Where(a => a.IsCompleted);
        }
        else if (SelectedAchievementStatus == "In Progress")
        {
            achs = achs.Where(a => !a.IsCompleted);
        }

        if (SelectedAchievementFilter == "Hidden / Secret")
        {
            achs = achs.Where(a => a.IsHidden);
        }
        else if (SelectedAchievementFilter != "All")
        {
            achs = achs.Where(a => a.Category.Equals(SelectedAchievementFilter, StringComparison.OrdinalIgnoreCase));
        }

        // Hide secret/hidden achievements unless ticked to show (default: not to show),
        // unless already completed (unlocked) or specifically filtering for Hidden / Secret
        if (!ShowHiddenAchievements && SelectedAchievementFilter != "Hidden / Secret")
        {
            achs = achs.Where(a => !a.IsHidden || a.IsCompleted);
        }

        if (!string.IsNullOrEmpty(query))
        {
            achs = achs.Where(a =>
                a.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                a.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                a.Category.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        int completed = Profile.Achievements.Count(a => a.IsCompleted);
        int total = Profile.Achievements.Count;
        AchievementSummary = $"{completed} of {total} Completed ({(total > 0 ? completed * 100 / total : 0)}%)";

        foreach (var a in achs.OrderByDescending(a => a.IsCompleted).ThenByDescending(a => a.ProgressPercent))
        {
            FilteredAchievements.Add(a);
        }
    }

    private void FilterCompendium()
    {
        if (Profile == null) return;

        FilteredRunestones.Clear();
        FilteredTutorials.Clear();

        string query = CompendiumSearchQuery.Trim();

        var runes = Profile.KnownRunestones.AsEnumerable();
        var tuts = Profile.KnownTutorials.AsEnumerable();

        if (!string.IsNullOrEmpty(query))
        {
            runes = runes.Where(r =>
                r.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                r.Content.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                r.Category.Contains(query, StringComparison.OrdinalIgnoreCase));

            tuts = tuts.Where(t =>
                t.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                t.Content.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var r in runes) FilteredRunestones.Add(r);
        foreach (var t in tuts) FilteredTutorials.Add(t);
    }

    private void FilterWorldPins()
    {
        FilteredWorldPins.Clear();
        if (SelectedWorld == null || SelectedWorld.Pins.Count == 0) return;

        // Determine reference point coordinates
        (float X, float Y, float Z) refPoint = (0f, 0f, 0f);
        if (SelectedPinReferencePoint == "Player Logout Location")
        {
            refPoint = SelectedWorld.HasLogoutPoint ? SelectedWorld.LogoutPoint : SelectedWorld.SpawnPoint;
        }
        else if (SelectedPinReferencePoint == "Player Bed / Spawn Point")
        {
            refPoint = SelectedWorld.HasCustomSpawn ? SelectedWorld.SpawnPoint : SelectedWorld.LogoutPoint;
        }
        else // "World Origin (0,0,0)"
        {
            refPoint = (0f, 0f, 0f);
        }

        // Calculate distance from reference point
        foreach (var pin in SelectedWorld.Pins)
        {
            float dx = pin.Position.X - refPoint.X;
            float dz = pin.Position.Z - refPoint.Z;
            pin.DistanceFromReference = (float)Math.Sqrt(dx * dx + dz * dz);
        }

        string query = PinSearchQuery.Trim();
        var pins = SelectedWorld.Pins.AsEnumerable();

        if (SelectedPinTypeFilter != "All")
        {
            pins = pins.Where(p => p.TypeName.Contains(SelectedPinTypeFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrEmpty(query))
        {
            pins = pins.Where(p =>
                p.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.TypeName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.RawName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Author.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        // Apply sorting criteria
        pins = SelectedPinSort switch
        {
            "Distance: Farthest First" => pins.OrderByDescending(p => p.DistanceFromReference),
            "Name (A - Z)" => pins.OrderBy(p => p.DisplayName),
            "Type" => pins.OrderBy(p => p.TypeName).ThenBy(p => p.DistanceFromReference),
            "Checked Status" => pins.OrderBy(p => p.IsChecked).ThenBy(p => p.DistanceFromReference),
            "Creator (My Pins First)" => pins.OrderByDescending(p => p.IsCreatedByMe).ThenBy(p => p.DistanceFromReference),
            _ => pins.OrderBy(p => p.DistanceFromReference) // Default: Closest First
        };

        foreach (var pin in pins)
        {
            FilteredWorldPins.Add(pin);
        }
    }

    public static string RemoveDiacritics(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (char c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public void Dispose()
    {
        TeardownFileWatcher();
        _debounceTimer?.Dispose();
    }
}
