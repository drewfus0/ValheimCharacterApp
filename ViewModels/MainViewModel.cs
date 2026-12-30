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
using Avalonia.Media.Imaging;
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
        OnPropertyChanged(nameof(OpenSaveFolderTooltip));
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
    private ForgeUpgradePrediction? _selectedItemForgePrediction;

    partial void OnSelectedItemChanged(InventoryItem? value)
    {
        SelectedItemForgePrediction = ForgeUpgradePredictor.Predict(value, Profile);
    }

    [ObservableProperty]
    private bool _isGridView = true;

    [ObservableProperty]
    private int _inventoryColumns = 8;

    [ObservableProperty]
    private int _inventoryRows = 4;

    [ObservableProperty]
    private string _inventoryMatrixHeader = "IN-GAME 8×4 INVENTORY MATRIX (32 SLOTS — ROW 0 = HOTBAR 1–8)";

    [ObservableProperty]
    private string _inventorySlotUsageText = "0 / 32 slots";

    [ObservableProperty]
    private bool _hasWiderPockets;

    [ObservableProperty]
    private bool _hasDeeperPockets;

    public Bitmap? WiderPocketsIcon => GameIconService.GetItemIcon("pocketicon1");
    public Bitmap? DeeperPocketsIcon => GameIconService.GetItemIcon("pocketicon2");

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

    public IReadOnlyList<CategoryFilterChip> SkillCategoryChips { get; }

    public ObservableCollection<SkillItem> FilteredSkills { get; } = new();

    public string SkillsSummary => Profile?.Skills.Count > 0
        ? $"{FilteredSkills.Count} of {Profile.Skills.Count} skills shown • Scale: 0–100"
        : "0 skills trained";

    // Statistics State
    private static readonly List<StatItem> EmptyStatList = new(0);
    private Avalonia.Threading.DispatcherTimer? _statSearchDebounceTimer;

    public event Action? StatsFilterResetRequested;

    [ObservableProperty]
    private string _statSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedStatDifficulty = "All";

    public IReadOnlyList<CategoryFilterChip> StatCategoryChips { get; }

    [ObservableProperty]
    private List<StatItem> _filteredStats = EmptyStatList;

    // Drop Counters State
    private static readonly List<DropCounterItem> EmptyDropList = new(0);

    public event Action? DropCountersFilterResetRequested;

    [ObservableProperty]
    private bool _groupDropCountersByItem = true;

    [ObservableProperty]
    private string _dropSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedDropScope = "All Rare Drops";

    [ObservableProperty]
    private string _selectedDropStarFilter = "All Stars";

    [ObservableProperty]
    private string _selectedDropBiomeFilter = "All Biomes";

    [ObservableProperty]
    private string _selectedDropSort = "Active & Soonest First";

    public IReadOnlyList<CategoryFilterChip> DropCategoryChips { get; }

    [ObservableProperty]
    private List<DropCounterItem> _filteredDropCounters = EmptyDropList;

    [ObservableProperty]
    private string _dropCountersSummary = string.Empty;

    [ObservableProperty]
    private string _dropCountersBannerMessage = string.Empty;

    [ObservableProperty]
    private bool _hasDropCountersBanner;

    [ObservableProperty]
    private int _imminentDropsCount;

    // Achievements State
    [ObservableProperty]
    private string _achievementSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedAchievementStatus = "All";

    [ObservableProperty]
    private bool _showHiddenAchievements;

    public IReadOnlyList<CategoryFilterChip> AchievementCategoryChips { get; }

    public ObservableCollection<AchievementItem> FilteredAchievements { get; } = new();

    [ObservableProperty]
    private string _achievementSummary = string.Empty;

    [ObservableProperty]
    private int _achievementCompletedCount;

    [ObservableProperty]
    private int _achievementLockedCount;

    [ObservableProperty]
    private int _achievementTotalCount;

    [ObservableProperty]
    private int _achievementCompletionPercent;

    public ObservableCollection<AchievementCategorySummary> AchievementCategorySummaries { get; } = new();
    public ObservableCollection<AchievementItem> ClosestAchievements { get; } = new();

    // Compendium & Stations
    [ObservableProperty]
    private string _compendiumSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedRunestoneCategory = "All";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoreRunestonesSelected))]
    [NotifyPropertyChangedFor(nameof(IsLoreTutorialsSelected))]
    private string _loreTextSubTab = "Runestones";

    public bool IsLoreRunestonesSelected => LoreTextSubTab == "Runestones";
    public bool IsLoreTutorialsSelected => LoreTextSubTab == "Tutorials";

    [ObservableProperty]
    private string _loreTextSummary = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTrackerTrophiesSelected))]
    [NotifyPropertyChangedFor(nameof(IsTrackerBiomesSelected))]
    [NotifyPropertyChangedFor(nameof(IsTrackerRecipesSelected))]
    private string _compendiumTrackerSubTab = "Trophies";

    public bool IsTrackerTrophiesSelected => CompendiumTrackerSubTab == "Trophies";
    public bool IsTrackerBiomesSelected => CompendiumTrackerSubTab == "Biomes";
    public bool IsTrackerRecipesSelected => CompendiumTrackerSubTab == "Recipes";

    [ObservableProperty]
    private string _compendiumTrackerSearchQuery = string.Empty;

    [ObservableProperty]
    private string _trophySummary = string.Empty;

    [ObservableProperty]
    private int _trophyCompletionPercent;

    [ObservableProperty]
    private string _biomeSummary = string.Empty;

    [ObservableProperty]
    private string _materialsRecipesSummary = string.Empty;

    public ObservableCollection<CraftingStationItem> UnlockedStations { get; } = new();
    public ObservableCollection<string> RunestoneCategories { get; } = new() { "All" };
    public ObservableCollection<LoreTextItem> FilteredRunestones { get; } = new();
    public ObservableCollection<LoreTextItem> FilteredTutorials { get; } = new();
    public ObservableCollection<CompendiumTrophyItem> FilteredCompendiumTrophies { get; } = new();
    public ObservableCollection<CompendiumBiomeItem> CompendiumBiomes { get; } = new();
    public ObservableCollection<CompendiumEntryItem> CompendiumMilestones { get; } = new();
    public ObservableCollection<CompendiumEntryItem> FilteredCompendiumEntries { get; } = new();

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

    // World Map Exploration State
    [ObservableProperty]
    private WriteableBitmap? _currentWorldMapBitmap;

    [ObservableProperty]
    private bool _showCartographyExploration = true;

    [ObservableProperty]
    private bool _showMapPinsOnCanvas = true;

    [ObservableProperty]
    private bool _showKeyPointsOnCanvas = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSplitView))]
    [NotifyPropertyChangedFor(nameof(IsMapOnlyView))]
    [NotifyPropertyChangedFor(nameof(IsPinsOnlyView))]
    [NotifyPropertyChangedFor(nameof(IsLinksView))]
    private string _selectedWorldViewMode = "Split"; // "Split", "MapOnly", "PinsOnly", "Links"

    public bool IsSplitView => SelectedWorldViewMode == "Split";
    public bool IsMapOnlyView => SelectedWorldViewMode == "MapOnly";
    public bool IsPinsOnlyView => SelectedWorldViewMode == "PinsOnly";
    public bool IsLinksView => SelectedWorldViewMode == "Links";

    // World Links Manager (separate m_worldData vs m_knownWorlds lists + manual overrides)
    public string WorldLinksStoragePath => WorldLinkStorageService.Instance.GetStorageFilePath();
    public ObservableCollection<WorldRecord> MapWorldRecords { get; } = new();
    public ObservableCollection<KnownWorldPlaytimeEntry> KnownWorldPlaytimes { get; } = new();

    [ObservableProperty]
    private WorldRecord? _selectedLinkMapRecord;

    partial void OnSelectedLinkMapRecordChanged(WorldRecord? value)
    {
        if (value != null)
        {
            ManualWorldLinkNameInput = value.LinkSource == "Unlinked" ? string.Empty : value.WorldName;
        }
    }

    [ObservableProperty]
    private string _manualWorldLinkNameInput = string.Empty;

    [ObservableProperty]
    private string _worldLinkStatusNotice = string.Empty;

    public ObservableCollection<WorldMapMarkerItem> VisibleMapMarkers { get; } = new();

    // Selected Map Point / Coordinate Inspector
    [ObservableProperty]
    private SelectedMapPoint? _selectedMapPoint;

    partial void OnSelectedMapPointChanged(SelectedMapPoint? value)
    {
        if (value != null)
        {
            value.MarkerScaleTransform = MarkerScaleTransform;
        }
    }

    public Avalonia.Media.ScaleTransform MarkerScaleTransform { get; } = new(1.0, 1.0);

    [ObservableProperty]
    private MapPinRecord? _selectedPin;

    public event Action<float, float>? CenterMapRequested;

    // Build Planner State
    private static readonly List<BuildPieceItem> EmptyBuildPieceList = new(0);
    private static readonly List<BuildResourceTotalItem> EmptyBuildResourceList = new(0);
    private readonly List<BuildPieceItem> _allBuildPieces = new();
    private readonly Dictionary<string, SelectedBuildPieceEntry> _selectedBuildById = new(StringComparer.OrdinalIgnoreCase);

    [ObservableProperty]
    private string _buildSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedBuildTool = "All Tools";

    [ObservableProperty]
    private string _selectedBuildStation = "All Stations";

    [ObservableProperty]
    private string _selectedBuildBiome = "All Biomes";

    [ObservableProperty]
    private string _selectedBuildStatus = "All Statuses";

    [ObservableProperty]
    private string _selectedBuildSort = "Category & Biome";

    public string[] BuildStatusFilters { get; } =
    [
        "All Statuses",
        "Unlocked Only",
        "Locked Only",
        "Built Before",
        "Unlocked (Not Built)"
    ];

    [ObservableProperty]
    private string _selectedBuildResourceSort = "Highest Quantity";

    public IReadOnlyList<CategoryFilterChip> BuildCategoryChips { get; }

    [ObservableProperty]
    private List<BuildPieceItem> _filteredBuildPieces = EmptyBuildPieceList;

    public ObservableCollection<SelectedBuildPieceEntry> SelectedBuildPieces { get; } = new();

    [ObservableProperty]
    private List<BuildResourceTotalItem> _totalBuildResources = EmptyBuildResourceList;

    [ObservableProperty]
    private string _buildCatalogSummary = string.Empty;

    [ObservableProperty]
    private long _buildTotalPiecesCount;

    [ObservableProperty]
    private int _buildSelectedTypesCount;

    [ObservableProperty]
    private int _buildUniqueResourcesCount;

    [ObservableProperty]
    private long _buildTotalResourceUnitsCount;

    [ObservableProperty]
    private string _buildStationsSummary = "None";

    [ObservableProperty]
    private string _buildBagCoverageSummary = "Select pieces to check bag";

    [ObservableProperty]
    private int _buildNoPortalCount;

    [ObservableProperty]
    private string _copyBuildListNotice = string.Empty;

    // Food Catalog & 3-Slot Meal Planner State
    private static readonly List<FoodRecipeItem> EmptyFoodList = new(0);
    private static readonly string[] FoodFocusNames = ["Health", "Stamina", "Eitr", "Balanced", "Feast", "Potion"];
    private readonly List<FoodRecipeItem> _allFoodRecipes = new();

    [ObservableProperty]
    private string _foodSearchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedFoodUnlockFilter = "Craftable Only";

    [ObservableProperty]
    private string _selectedFoodBiome = "All Biomes";

    [ObservableProperty]
    private string _selectedFoodStation = "All Stations";

    [ObservableProperty]
    private string _selectedFoodSort = "Biome Progression";

    public string[] FoodUnlockFilters { get; } =
    [
        "Craftable Only",
        "All Foods",
        "Locked Only",
        "In Bag"
    ];

    public string[] FoodBiomeFilters { get; } =
    [
        "All Biomes", "Meadows", "Black Forest", "Ocean", "Swamp",
        "Mountain", "Plains", "Mistlands", "Ashlands", "Deep North"
    ];

    public string[] FoodStationFilters { get; } =
    [
        "All Stations", "Cooking Station", "Cauldron", "Food Prep Table", "Stone Oven", "Smoker", "Mead Ketill"
    ];

    public string[] FoodSortOptions { get; } =
    [
        "Biome Progression",
        "Highest Health",
        "Highest Stamina",
        "Highest Eitr",
        "Highest Total Stats",
        "Longest Duration",
        "Name (A - Z)"
    ];

    public IReadOnlyList<CategoryFilterChip> FoodFocusChips { get; }

    [ObservableProperty]
    private List<FoodRecipeItem> _filteredFoodRecipes = EmptyFoodList;

    [ObservableProperty]
    private string _foodCatalogSummary = string.Empty;

    [ObservableProperty]
    private int _craftableFoodCount;

    [ObservableProperty]
    private int _totalFoodCount;

    [ObservableProperty]
    private string _bestCraftableHealthSummary = "None unlocked";

    [ObservableProperty]
    private string _bestCraftableStaminaSummary = "None unlocked";

    [ObservableProperty]
    private string _bestCraftableEitrSummary = "None unlocked";

    public ObservableCollection<FoodRecipeItem> SelectedMealFoods { get; } = new();

    [ObservableProperty]
    private int _mealTotalHealth = 25;

    [ObservableProperty]
    private int _mealTotalStamina = 50;

    [ObservableProperty]
    private int _mealTotalEitr;

    [ObservableProperty]
    private int _mealTotalRegen;

    [ObservableProperty]
    private string _mealSlotsHeader = "0 / 3 Meal Slots";

    // Saved Build Plans State
    public ObservableCollection<SavedBuildPlan> SavedBuildPlans { get; } = new();

    [ObservableProperty]
    private SavedBuildPlan? _selectedBuildPlan;

    [ObservableProperty]
    private string _newPlanName = string.Empty;

    [ObservableProperty]
    private string _savedPlanStatusNotice = string.Empty;

    [ObservableProperty]
    private bool _hasSavedPlans;

    // Station Assistance & Upgrades State
    public ObservableCollection<MissingStationItem> MissingStations { get; } = new();

    [ObservableProperty]
    private bool _hasMissingStations;

    [ObservableProperty]
    private string _missingStationsSummary = string.Empty;

    public ObservableCollection<StationUpgradeGroup> ActiveStationUpgradeGroups { get; } = new();

    [ObservableProperty]
    private bool _hasStationUpgradeGroups;

    public bool HasSelectedBuildPieces => SelectedBuildPieces.Count > 0;
    public bool HasNoSelectedBuildPieces => SelectedBuildPieces.Count == 0;
    public bool HasBuildNoPortalItems => BuildNoPortalCount > 0;

    public List<string> BuildToolFilters { get; } = new()
    {
        "All Tools", "Hammer", "Cultivator", "Hoe", "Serving Tray"
    };

    public List<string> BuildStationFilters { get; } = new()
    {
        "All Stations", "Workbench", "Stonecutter", "Forge", "Black Forge", "Artisan Table", "Galdr Table", "No Station"
    };

    public List<string> BuildBiomeFilters { get; } = new()
    {
        "All Biomes", "Meadows", "Black Forest", "Ocean", "Swamp", "Mountain", "Plains", "Mistlands", "Ashlands", "Deep North"
    };

    public List<string> BuildSortOptions { get; } = new()
    {
        "Category & Biome", "Name (A - Z)", "Biome Progression", "Selected First"
    };

    public List<string> BuildResourceSortOptions { get; } = new()
    {
        "Highest Quantity", "Missing First", "Biome Progression", "Name (A - Z)"
    };

    // Food Buffs
    public ObservableCollection<FoodBuff> ActiveFoods { get; } = new();

    // Filter Options
    public List<string> ItemCategories { get; } = new()
    {
        "All", "Weapon", "Armor", "Tool", "Consumable", "Utility", "Material", "Trophy", "Misc"
    };

    public List<string> StatDifficulties { get; } = new()
    {
        "All", "Default", "Raw (All)", "Any", "Casual", "Easy", "Very Easy", "Hard", "Very Hard", "Hardcore", "Hammer"
    };

    public List<string> AchievementStatusFilters { get; } = new()
    {
        "All", "In Progress", "Completed"
    };

    public List<string> DropScopeFilters { get; } = new()
    {
        "All Rare Drops",
        "Active Counters (Unique)",
        "Active Counters (All Creatures)",
        "Guaranteed Next Kill",
        "Guaranteed (All Creatures)",
        "Imminent (≤ 5 Kills)",
        "Imminent (All Creatures)",
        "Unstarted Only"
    };

    public List<string> DropStarFilters { get; } = new()
    {
        "All Stars", "0★ Base", "1★", "2★"
    };

    public List<string> DropBiomeFilters { get; } = new()
    {
        "All Biomes", "Meadows", "Black Forest", "Ocean", "Swamp", "Mountain", "Plains", "Mistlands", "Ashlands", "Deep North"
    };

    public List<string> DropSortOptions { get; } = new()
    {
        "Active & Soonest First",
        "Drop Chance: Lowest First",
        "Drop Chance: Highest First",
        "Longest Max Gap",
        "Biome Progression",
        "Item Name (A - Z)",
        "Creature Name (A - Z)"
    };

    public List<string> PinTypeFilters { get; } = new()
    {
        "All", "Portal", "Base / House", "Death / Tombstone", "Boss Altar", "Point of Interest", "Campfire", "Rune Marker"
    };

    private static readonly string[] SkillCategoryNames =
    {
        "Weapons & Combat",
        "Magic",
        "Defense & Tactics",
        "Tools & Gathering",
        "Movement & Survival",
        "Crafting & Homestead"
    };

    private static readonly string[] StatCategoryNames =
    {
        "Combat",
        "Enemy Kills",
        "Mortality",
        "Crafting & Building",
        "Items Crafted",
        "Building Pieces",
        "Gathering & Agriculture",
        "Harvested & Foraged",
        "Food Consumed",
        "Exploration & Travel",
        "Items Picked Up",
        "General"
    };

    private static readonly string[] DropCategoryNames =
    {
        "Trophies",
        "Moulds & Keys",
        "Gems & Treasure",
        "Materials & Food"
    };

    private static readonly string[] AchievementCategoryNames =
    {
        "Bosses & Biomes",
        "Survival & Combat",
        "Building & Crafting",
        "Exploration & Travel",
        "Mortality",
        "Milestone"
    };

    private static readonly string[] BuildCategoryNames =
    {
        "Building",
        "Heavy Build",
        "Crafting",
        "Furniture",
        "Misc",
        "Farming & Terrain",
        "Feasts & Platters"
    };

    public MainViewModel()
    {
        SkillCategoryChips = SkillCategoryNames
            .Select(cat => new CategoryFilterChip(cat, SkillItem.GetCategoryPalette(cat), FilterSkills))
            .ToArray();

        StatCategoryChips = StatCategoryNames
            .Select(cat => new CategoryFilterChip(cat, StatItem.GetCategoryPalette(cat), FilterStats))
            .ToArray();

        DropCategoryChips = DropCategoryNames
            .Select(cat => new CategoryFilterChip(cat, DropCounterItem.GetCategoryPalette(cat), FilterDropCounters))
            .ToArray();

        AchievementCategoryChips = AchievementCategoryNames
            .Select(cat => new CategoryFilterChip(cat, AchievementItem.GetCategoryPalette(cat), FilterAchievements))
            .ToArray();

        BuildCategoryChips = BuildCategoryNames
            .Select(cat =>
            {
                var chip = new CategoryFilterChip(cat, BuildPieceItem.GetCategoryPalette(cat), FilterBuildPieces);
                if (cat == "Feasts & Platters")
                {
                    chip.SetSelectedSilent(false);
                }
                return chip;
            })
            .ToArray();

        InitializeBuildCatalog();
        InitializeSavedBuildPlans();

        FoodFocusChips = FoodFocusNames
            .Select(f => new CategoryFilterChip(f, FoodRecipeItem.GetFocusPalette(f), FilterFoodRecipes))
            .ToArray();
        InitializeFoodCatalog();

        // Pre-populate base 32 grid slots (8 columns x 4 rows); dynamically resized per character on load
        RebuildInventoryGridSlots(8, 4);

        FilterBuildPieces();
        RecalculateBuildResources();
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
                RemoveDiacritics(f.StorageLabel).Contains(query, StringComparison.OrdinalIgnoreCase) ||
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
        OnPropertyChanged(nameof(OpenSaveFolderTooltip));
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

    public string? ActiveSaveFilePath =>
        !string.IsNullOrEmpty(Profile?.FilePath) ? Profile.FilePath : SelectedFile?.Path;

    public string OpenSaveFolderTooltip
    {
        get
        {
            string? filePath = ActiveSaveFilePath;
            string? dir = !string.IsNullOrEmpty(filePath)
                ? Path.GetDirectoryName(filePath)
                : CharacterFileService.GetDefaultCharactersDirectory();

            return !string.IsNullOrEmpty(dir)
                ? $"Open character save folder ({dir})"
                : "Open folder containing the character save file";
        }
    }

    [RelayCommand]
    public void OpenSaveFolder()
    {
        var (success, message) = CharacterFileService.OpenSaveFolder(ActiveSaveFilePath);
        if (success)
        {
            ErrorMessage = null;
            StatusMessage = message;
        }
        else
        {
            ErrorMessage = message;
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

        // Active Foods
        ActiveFoods.Clear();
        foreach (var food in Profile.ActiveFoods) ActiveFoods.Add(food);

        // Visited Worlds
        Worlds.Clear();
        foreach (var w in Profile.Worlds) Worlds.Add(w);
        SelectedWorld = Worlds.FirstOrDefault();
        RefreshWorldLinkLists();

        // Stations
        UnlockedStations.Clear();
        foreach (var st in Profile.UnlockedStations) UnlockedStations.Add(st);

        // Precompute Forge of Potential upgrade predictions for all inventory items
        foreach (var inv in Profile.Inventory)
        {
            inv.ForgePrediction = ForgeUpgradePredictor.Predict(inv, Profile);
        }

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

        // Reset item selection if it does not belong to current profile
        if (SelectedItem != null && !Profile.Inventory.Contains(SelectedItem))
        {
            SelectedItem = null;
        }

        // Update dynamic Inventory Grid Slots (base 8x4, expanded by Wider/Deeper Pockets to 8x5 / 8x6+)
        int cols = Math.Max(8, Profile.InventoryWidth);
        int rows = Math.Max(4, Profile.InventoryHeight);
        RebuildInventoryGridSlots(cols, rows);

        int totalSlots = cols * rows;
        InventoryMatrixHeader = $"IN-GAME {cols}×{rows} INVENTORY MATRIX ({totalSlots} SLOTS — ROW 0 = HOTBAR 1–8)";
        InventorySlotUsageText = $"{Profile.Inventory.Count} / {totalSlots} slots";
        HasWiderPockets = Profile.HasWiderPockets;
        HasDeeperPockets = Profile.HasDeeperPockets;

        var itemsByCoord = new Dictionary<(int X, int Y), InventoryItem>(Profile.Inventory.Count);
        foreach (var inv in Profile.Inventory)
        {
            itemsByCoord[(inv.GridX, inv.GridY)] = inv;
        }

        for (int i = 0; i < InventoryGridSlots.Count; i++)
        {
            var slot = InventoryGridSlots[i];
            itemsByCoord.TryGetValue((slot.GridX, slot.GridY), out var match);
            slot.Item = match;
            slot.IsSelected = match != null && match == SelectedItem;
        }

        FilterInventory();
        SelectedItemForgePrediction = SelectedItem?.ForgePrediction ?? ForgeUpgradePredictor.Predict(SelectedItem, Profile);
        FilterSkills();
        FilterStats();
        FilterDropCounters();
        FilterAchievements();
        FilterCompendium();
        FilterWorldPins();
        RefreshBuildPieceCharacterStatus();
        RecalculateBuildResources();
        RefreshFoodCharacterStatus();
    }

    private void RefreshWorldLinkLists(long? preserveMapUid = null)
    {
        MapWorldRecords.Clear();
        KnownWorldPlaytimes.Clear();
        if (Profile == null) return;

        long targetUid = preserveMapUid ?? SelectedLinkMapRecord?.WorldId ?? SelectedWorld?.WorldId ?? 0;

        foreach (var w in Profile.Worlds.Where(w => w.WorldId != 0))
        {
            MapWorldRecords.Add(w);
        }

        SelectedLinkMapRecord = MapWorldRecords.FirstOrDefault(w => w.WorldId == targetUid)
                                ?? MapWorldRecords.FirstOrDefault();

        foreach (var kvp in Profile.KnownWorldPlayTimes.OrderByDescending(k => k.Value))
        {
            var linked = Profile.Worlds.FirstOrDefault(w =>
                w.WorldId != 0 && w.WorldName.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase));

            KnownWorldPlaytimes.Add(new KnownWorldPlaytimeEntry
            {
                WorldName = kvp.Key,
                PlayTimeHours = kvp.Value / 3600f,
                LinkedWorldId = linked?.WorldId,
                LinkedSource = linked?.LinkSourceBadge ?? string.Empty,
                LinkToSelectedCommand = LinkKnownWorldToSelectedCommand
            });
        }
    }

    private void ReapplyWorldLinksAndRefresh(long? keepSelectedUid)
    {
        if (Profile == null) return;

        long prevSelectedWorldId = keepSelectedUid ?? SelectedWorld?.WorldId ?? 0;
        FchParser.ResolveWorldLinks(Profile);

        Worlds.Clear();
        foreach (var w in Profile.Worlds) Worlds.Add(w);

        SelectedWorld = Worlds.FirstOrDefault(w => w.WorldId == prevSelectedWorldId && prevSelectedWorldId != 0)
                        ?? Worlds.FirstOrDefault();

        RefreshWorldLinkLists(prevSelectedWorldId);
    }

    [RelayCommand]
    private void SaveManualWorldLink()
    {
        if (SelectedLinkMapRecord == null || SelectedLinkMapRecord.WorldId == 0)
        {
            WorldLinkStatusNotice = "Select a map record (left list) first.";
            return;
        }

        string name = ManualWorldLinkNameInput.Trim();
        if (string.IsNullOrEmpty(name))
        {
            WorldLinkStatusNotice = "Enter a world/server name or click 'Link' on a playtime entry.";
            return;
        }

        long uid = SelectedLinkMapRecord.WorldId;
        WorldLinkStorageService.Instance.SetLink(uid, name);
        ReapplyWorldLinksAndRefresh(uid);
        WorldLinkStatusNotice = $"✓ Saved manual link: UID {uid} → \"{name}\"";
    }

    [RelayCommand]
    private void RemoveManualWorldLink()
    {
        if (SelectedLinkMapRecord == null || SelectedLinkMapRecord.WorldId == 0) return;

        long uid = SelectedLinkMapRecord.WorldId;
        bool removed = WorldLinkStorageService.Instance.RemoveLink(uid);
        ReapplyWorldLinksAndRefresh(uid);
        WorldLinkStatusNotice = removed
            ? $"Removed manual link for UID {uid} (reverted to auto / .fwl)."
            : $"UID {uid} does not have a manual link saved.";
    }

    [RelayCommand]
    private void LinkKnownWorldToSelected(string? worldName)
    {
        if (string.IsNullOrWhiteSpace(worldName)) return;
        if (SelectedLinkMapRecord == null || SelectedLinkMapRecord.WorldId == 0)
        {
            WorldLinkStatusNotice = "Select a map record on the left first, then click Link.";
            return;
        }

        long uid = SelectedLinkMapRecord.WorldId;
        ManualWorldLinkNameInput = worldName;
        WorldLinkStorageService.Instance.SetLink(uid, worldName);
        ReapplyWorldLinksAndRefresh(uid);
        WorldLinkStatusNotice = $"✓ Linked UID {uid} → \"{worldName}\" (saved to world_links.json)";
    }

    private void RebuildInventoryGridSlots(int cols, int rows)
    {
        InventoryColumns = cols;
        InventoryRows = rows;
        int totalSlots = cols * rows;

        if (InventoryGridSlots.Count == totalSlots &&
            (totalSlots == 0 || (InventoryGridSlots[^1].GridX == cols - 1 && InventoryGridSlots[^1].GridY == rows - 1)))
        {
            return;
        }

        InventoryGridSlots.Clear();
        for (int i = 0; i < totalSlots; i++)
        {
            InventoryGridSlots.Add(new InventorySlotViewModel
            {
                SlotIndex = i,
                GridX = i % cols,
                GridY = i / cols,
                OnSelected = SelectSlot
            });
        }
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

    partial void OnStatSearchQueryChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            _statSearchDebounceTimer?.Stop();
            FilterStats();
            return;
        }

        if (_statSearchDebounceTimer == null)
        {
            _statSearchDebounceTimer = new Avalonia.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(55)
            };
            _statSearchDebounceTimer.Tick += (_, _) =>
            {
                _statSearchDebounceTimer.Stop();
                FilterStats();
            };
        }

        _statSearchDebounceTimer.Stop();
        _statSearchDebounceTimer.Start();
    }

    partial void OnSelectedStatDifficultyChanged(string value) => FilterStats();

    partial void OnGroupDropCountersByItemChanged(bool value) => FilterDropCounters();
    partial void OnDropSearchQueryChanged(string value) => FilterDropCounters();
    partial void OnSelectedDropScopeChanged(string value) => FilterDropCounters();
    partial void OnSelectedDropStarFilterChanged(string value) => FilterDropCounters();
    partial void OnSelectedDropBiomeFilterChanged(string value) => FilterDropCounters();
    partial void OnSelectedDropSortChanged(string value) => FilterDropCounters();

    partial void OnAchievementSearchQueryChanged(string value) => FilterAchievements();
    partial void OnSelectedAchievementStatusChanged(string value) => FilterAchievements();
    partial void OnShowHiddenAchievementsChanged(bool value) => FilterAchievements();

    [RelayCommand]
    private void SelectAllSkillCategories() => SetAllChips(SkillCategoryChips, true, FilterSkills);

    [RelayCommand]
    private void ClearAllSkillCategories() => SetAllChips(SkillCategoryChips, false, FilterSkills);

    [RelayCommand]
    private void SelectAllStatCategories() => SetAllChips(StatCategoryChips, true, FilterStats);

    [RelayCommand]
    private void ClearAllStatCategories() => SetAllChips(StatCategoryChips, false, FilterStats);

    [RelayCommand]
    private void SelectAllDropCategories() => SetAllChips(DropCategoryChips, true, FilterDropCounters);

    [RelayCommand]
    private void ClearAllDropCategories() => SetAllChips(DropCategoryChips, false, FilterDropCounters);

    [RelayCommand]
    private void SelectAllAchievementCategories() => SetAllChips(AchievementCategoryChips, true, FilterAchievements);

    [RelayCommand]
    private void ClearAllAchievementCategories() => SetAllChips(AchievementCategoryChips, false, FilterAchievements);

    [RelayCommand]
    private void SelectAllBuildCategories() => SetAllChips(BuildCategoryChips, true, FilterBuildPieces);

    [RelayCommand]
    private void ClearAllBuildCategories() => SetAllChips(BuildCategoryChips, false, FilterBuildPieces);

    partial void OnBuildSearchQueryChanged(string value) => FilterBuildPieces();

    partial void OnSelectedBuildToolChanged(string value)
    {
        if (value == "Serving Tray")
        {
            var feastChip = BuildCategoryChips.FirstOrDefault(c => c.Category == "Feasts & Platters");
            if (feastChip is { IsSelected: false })
            {
                feastChip.SetSelectedSilent(true);
            }
        }
        else if (value is "Cultivator" or "Hoe")
        {
            var farmChip = BuildCategoryChips.FirstOrDefault(c => c.Category == "Farming & Terrain");
            if (farmChip is { IsSelected: false })
            {
                farmChip.SetSelectedSilent(true);
            }
        }

        FilterBuildPieces();
    }

    partial void OnSelectedBuildStationChanged(string value) => FilterBuildPieces();
    partial void OnSelectedBuildBiomeChanged(string value) => FilterBuildPieces();
    partial void OnSelectedBuildStatusChanged(string value) => FilterBuildPieces();
    partial void OnSelectedBuildSortChanged(string value) => FilterBuildPieces();
    partial void OnSelectedBuildResourceSortChanged(string value) => RecalculateBuildResources();

    [RelayCommand]
    private void SelectAllFoodFocuses() => SetAllChips(FoodFocusChips, true, FilterFoodRecipes);

    [RelayCommand]
    private void ClearAllFoodFocuses() => SetAllChips(FoodFocusChips, false, FilterFoodRecipes);

    partial void OnFoodSearchQueryChanged(string value) => FilterFoodRecipes();
    partial void OnSelectedFoodUnlockFilterChanged(string value) => FilterFoodRecipes();
    partial void OnSelectedFoodBiomeChanged(string value) => FilterFoodRecipes();
    partial void OnSelectedFoodStationChanged(string value) => FilterFoodRecipes();
    partial void OnSelectedFoodSortChanged(string value) => FilterFoodRecipes();

    [RelayCommand]
    private void ClearMealPlan()
    {
        foreach (var f in SelectedMealFoods)
        {
            f.IsInMealPlan = false;
        }
        SelectedMealFoods.Clear();
        RecalculateMealTotals();
    }

    private void InitializeFoodCatalog()
    {
        _allFoodRecipes.Clear();
        foreach (var raw in ValheimGameData.Instance.FoodRecipes)
        {
            _allFoodRecipes.Add(new FoodRecipeItem(
                raw.Token,
                raw.RecipeTokens,
                raw.Name,
                raw.Biome,
                raw.Station,
                raw.StationLevel,
                raw.Health,
                raw.Stamina,
                raw.Eitr,
                raw.DurationMin,
                raw.Regen,
                raw.Focus,
                raw.Ingredients,
                raw.Effect,
                ToggleMealFood));
        }
        TotalFoodCount = _allFoodRecipes.Count;
        FilterFoodRecipes();
    }

    private void ToggleMealFood(FoodRecipeItem food)
    {
        if (food.IsInMealPlan)
        {
            food.IsInMealPlan = false;
            SelectedMealFoods.Remove(food);
        }
        else
        {
            if (SelectedMealFoods.Count >= 3)
            {
                var oldest = SelectedMealFoods[0];
                oldest.IsInMealPlan = false;
                SelectedMealFoods.RemoveAt(0);
            }
            food.IsInMealPlan = true;
            SelectedMealFoods.Add(food);
        }
        RecalculateMealTotals();
    }

    private void RecalculateMealTotals()
    {
        int hp = 25; // Valheim base health
        int stam = 50; // Valheim base stamina
        int eitr = 0;
        int regen = 0;

        foreach (var f in SelectedMealFoods)
        {
            hp += f.Health;
            stam += f.Stamina;
            eitr += f.Eitr;
            regen += f.Regen;
        }

        MealTotalHealth = hp;
        MealTotalStamina = stam;
        MealTotalEitr = eitr;
        MealTotalRegen = regen;
        MealSlotsHeader = $"{SelectedMealFoods.Count} / 3 Meal Slots";
    }

    private void RefreshFoodCharacterStatus()
    {
        if (Profile == null)
        {
            foreach (var f in _allFoodRecipes)
            {
                f.IsCraftable = false;
                f.InBagCount = 0;
                f.IsCurrentlyActive = false;
                f.TimesCrafted = 0;
                f.TimesEaten = 0;
            }
            CraftableFoodCount = 0;
            BestCraftableHealthSummary = "Load a character";
            BestCraftableStaminaSummary = "Load a character";
            BestCraftableEitrSummary = "Load a character";
            FilterFoodRecipes();
            return;
        }

        var knownRecipes = new HashSet<string>(Profile.Compendium.KnownRecipes, StringComparer.OrdinalIgnoreCase);
        var activeFoodNames = new HashSet<string>(Profile.ActiveFoods.Select(a => a.DisplayName), StringComparer.OrdinalIgnoreCase);

        // Count food stacks in bag by localized display name
        var bagByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var inv in Profile.Inventory)
        {
            if (string.IsNullOrEmpty(inv.DisplayName)) continue;
            bagByName[inv.DisplayName] = bagByName.TryGetValue(inv.DisplayName, out int existing)
                ? existing + inv.Stack
                : inv.Stack;
        }

        int craftableCount = 0;
        foreach (var food in _allFoodRecipes)
        {
            int crafted = Profile.ItemsCrafted.TryGetValue(food.Token, out float cr) ? (int)Math.Round(cr) : 0;
            int eaten = Profile.FoodsConsumed.TryGetValue(food.Token, out float ea) ? (int)Math.Round(ea) : 0;

            bool unlocked = crafted > 0 || food.RecipeTokens.Any(rt => knownRecipes.Contains(rt));
            if (unlocked) craftableCount++;

            food.IsCraftable = unlocked;
            food.InBagCount = bagByName.TryGetValue(food.Name, out int bagCnt) ? bagCnt : 0;
            food.IsCurrentlyActive = activeFoodNames.Contains(food.Name);
            food.TimesCrafted = crafted;
            food.TimesEaten = eaten;
        }

        CraftableFoodCount = craftableCount;

        var craftableFoods = _allFoodRecipes.Where(f => f.IsCraftable && f.IsFood).ToList();
        var bestHp = craftableFoods.OrderByDescending(f => f.Health).ThenByDescending(f => f.TotalStats).FirstOrDefault();
        var bestStam = craftableFoods.OrderByDescending(f => f.Stamina).ThenByDescending(f => f.TotalStats).FirstOrDefault();
        var bestEitr = craftableFoods.Where(f => f.Eitr > 0).OrderByDescending(f => f.Eitr).ThenByDescending(f => f.TotalStats).FirstOrDefault();

        BestCraftableHealthSummary = bestHp != null ? $"{bestHp.Name} (❤️ {bestHp.Health})" : "None unlocked";
        BestCraftableStaminaSummary = bestStam != null ? $"{bestStam.Name} (⚡ {bestStam.Stamina})" : "None unlocked";
        BestCraftableEitrSummary = bestEitr != null ? $"{bestEitr.Name} (✨ {bestEitr.Eitr})" : "None unlocked";

        FilterFoodRecipes();
    }

    private void FilterFoodRecipes()
    {
        var activeFocuses = BuildActiveCategorySet(FoodFocusChips, out int activeCount);
        if (activeCount == 0)
        {
            FilteredFoodRecipes = EmptyFoodList;
            FoodCatalogSummary = $"0 shown • {CraftableFoodCount} of {TotalFoodCount} craftable";
            return;
        }

        IEnumerable<FoodRecipeItem> query = _allFoodRecipes;

        if (activeFocuses != null)
        {
            query = query.Where(f => activeFocuses.Contains(f.Focus));
        }

        query = SelectedFoodUnlockFilter switch
        {
            "Craftable Only" => query.Where(f => f.IsCraftable),
            "Locked Only" => query.Where(f => !f.IsCraftable),
            "In Bag" => query.Where(f => f.HasInBag),
            _ => query
        };

        if (SelectedFoodBiome != "All Biomes")
        {
            query = query.Where(f => f.Biome.Equals(SelectedFoodBiome, StringComparison.OrdinalIgnoreCase));
        }

        if (SelectedFoodStation != "All Stations")
        {
            query = query.Where(f => f.Station.Equals(SelectedFoodStation, StringComparison.OrdinalIgnoreCase));
        }

        string normQuery = BuildPieceItem.NormalizeSearch(FoodSearchQuery);
        if (normQuery.Length > 0)
        {
            query = query.Where(f => f.MatchesQuery(normQuery));
        }

        var gd = ValheimGameData.Instance;
        query = SelectedFoodSort switch
        {
            "Highest Health" => query.OrderByDescending(f => f.Health).ThenByDescending(f => f.Stamina).ThenBy(f => f.Name),
            "Highest Stamina" => query.OrderByDescending(f => f.Stamina).ThenByDescending(f => f.Health).ThenBy(f => f.Name),
            "Highest Eitr" => query.OrderByDescending(f => f.Eitr).ThenByDescending(f => f.TotalStats).ThenBy(f => f.Name),
            "Highest Total Stats" => query.OrderByDescending(f => f.TotalStats).ThenByDescending(f => f.DurationMin).ThenBy(f => f.Name),
            "Longest Duration" => query.OrderByDescending(f => f.DurationMin).ThenByDescending(f => f.TotalStats).ThenBy(f => f.Name),
            "Name (A - Z)" => query.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase),
            _ => query.OrderByDescending(f => gd.GetBiomeRank(f.Biome)).ThenByDescending(f => f.TotalStats).ThenBy(f => f.Name)
        };

        var list = query.ToList();
        FilteredFoodRecipes = list;
        FoodCatalogSummary = $"{list.Count} shown • {CraftableFoodCount} of {TotalFoodCount} craftable";
    }

    private static void SetAllChips(IReadOnlyList<CategoryFilterChip> chips, bool selected, Action refreshAction)
    {
        bool anyChanged = false;
        for (int i = 0; i < chips.Count; i++)
        {
            if (chips[i].IsSelected != selected)
            {
                chips[i].SetSelectedSilent(selected);
                anyChanged = true;
            }
        }

        if (anyChanged)
        {
            refreshAction();
        }
    }

    private static HashSet<string>? BuildActiveCategorySet(IReadOnlyList<CategoryFilterChip> chips, out int activeCount)
    {
        activeCount = 0;
        for (int i = 0; i < chips.Count; i++)
        {
            if (chips[i].IsSelected)
            {
                activeCount++;
            }
        }

        if (activeCount == 0 || activeCount == chips.Count)
        {
            return null;
        }

        var set = new HashSet<string>(activeCount, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < chips.Count; i++)
        {
            if (chips[i].IsSelected)
            {
                set.Add(chips[i].Category);
            }
        }

        return set;
    }

    partial void OnCompendiumSearchQueryChanged(string value) => FilterCompendium();
    partial void OnSelectedRunestoneCategoryChanged(string value) => FilterCompendium();
    partial void OnCompendiumTrackerSearchQueryChanged(string value) => FilterCompendiumTracker();

    [RelayCommand]
    private void SetLoreTextSubTab(string tab)
    {
        if (!string.IsNullOrWhiteSpace(tab))
        {
            LoreTextSubTab = tab;
        }
    }

    [RelayCommand]
    private void SetCompendiumTrackerSubTab(string tab)
    {
        if (!string.IsNullOrWhiteSpace(tab))
        {
            CompendiumTrackerSubTab = tab;
        }
    }

    partial void OnShowCartographyExplorationChanged(bool value) => UpdateCurrentWorldMap();
    partial void OnShowMapPinsOnCanvasChanged(bool value) => RefreshMapMarkers();
    partial void OnShowKeyPointsOnCanvasChanged(bool value) => RefreshMapMarkers();
    partial void OnSelectedPinChanged(MapPinRecord? value)
    {
        if (value != null)
        {
            SelectedMapPoint = SelectedMapPoint.FromPin(value, SelectedWorld);
            CenterMapRequested?.Invoke(value.Position.X, value.Position.Z);
        }
    }
    partial void OnSelectedWorldChanged(WorldRecord? value)
    {
        SelectedMapPoint = null;
        SelectedPin = null;
        UpdateCurrentWorldMap();
        FilterWorldPins();
    }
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

    private void FilterSkills()
    {
        if (Profile == null) return;
        FilteredSkills.Clear();

        var activeCategories = BuildActiveCategorySet(SkillCategoryChips, out int activeCount);
        if (activeCount == 0)
        {
            OnPropertyChanged(nameof(SkillsSummary));
            return;
        }

        string query = SkillSearchQuery.Trim();
        var skills = Profile.Skills.AsEnumerable();

        if (activeCategories != null)
        {
            skills = skills.Where(s => activeCategories.Contains(s.Category));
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

    private void FilterStats()
    {
        _statSearchDebounceTimer?.Stop();

        if (Profile == null)
        {
            FilteredStats = EmptyStatList;
            return;
        }

        var activeCategories = BuildActiveCategorySet(StatCategoryChips, out int activeCount);
        if (activeCount == 0)
        {
            FilteredStats = EmptyStatList;
            StatsFilterResetRequested?.Invoke();
            return;
        }

        List<StatItem> source;
        if (SelectedStatDifficulty == "All")
        {
            source = Profile.AllDifficultyStats;
        }
        else if (!Profile.StatsByDifficulty.TryGetValue(SelectedStatDifficulty, out var diffList))
        {
            source = EmptyStatList;
        }
        else
        {
            source = diffList;
        }

        bool filterCategory = activeCategories != null;
        string query = StatSearchQuery.Trim();
        bool filterQuery = query.Length > 0;

        if (!filterCategory && !filterQuery)
        {
            FilteredStats = source;
            StatsFilterResetRequested?.Invoke();
            return;
        }

        string[]? tokens = filterQuery && query.Contains(' ')
            ? query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            : null;
        if (tokens is { Length: <= 1 })
        {
            tokens = null;
        }

        var results = new List<StatItem>(Math.Min(source.Count, 256));

        for (int i = 0; i < source.Count; i++)
        {
            var item = source[i];
            if (filterCategory && !activeCategories!.Contains(item.Category))
            {
                continue;
            }

            if (filterQuery && !item.MatchesQuery(query, tokens))
            {
                continue;
            }

            results.Add(item);
        }

        FilteredStats = results;
        StatsFilterResetRequested?.Invoke();
    }


    private void FilterAchievements()
    {
        if (Profile == null) return;
        FilteredAchievements.Clear();

        int completed = Profile.Achievements.Count(a => a.IsCompleted);
        int total = Profile.Achievements.Count;
        AchievementCompletedCount = completed;
        AchievementTotalCount = total;
        AchievementLockedCount = Math.Max(0, total - completed);
        AchievementCompletionPercent = total > 0 ? (int)Math.Round(completed * 100.0 / total) : 0;
        AchievementSummary = $"{completed} of {total} Completed ({AchievementCompletionPercent}%)";

        // Update Category Breakdown Summary
        AchievementCategorySummaries.Clear();
        foreach (var grp in Profile.Achievements
            .GroupBy(a => a.Category)
            .OrderByDescending(g => g.Count(a => a.IsCompleted))
            .ThenBy(g => g.Key))
        {
            AchievementCategorySummaries.Add(new AchievementCategorySummary
            {
                Category = grp.Key,
                Completed = grp.Count(a => a.IsCompleted),
                Total = grp.Count(),
                AccentColor = grp.First().CategoryAccentColor
            });
        }

        // Update Closest-to-Unlocking highlights (top 5 non-hidden or revealed incomplete achievements with progress > 0)
        ClosestAchievements.Clear();
        foreach (var closest in Profile.Achievements
            .Where(a => !a.IsCompleted && (!a.IsHidden || ShowHiddenAchievements || a.IsLockedRevealed) && a.ProgressPercent > 0)
            .OrderByDescending(a => a.ProgressPercent)
            .ThenBy(a => a.Title)
            .Take(5))
        {
            ClosestAchievements.Add(closest);
        }

        var activeCategories = BuildActiveCategorySet(AchievementCategoryChips, out int activeCount);
        if (activeCount == 0)
        {
            return;
        }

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

        if (activeCategories != null)
        {
            achs = achs.Where(a => activeCategories.Contains(a.Category));
        }

        // Hide secret/hidden achievements unless ticked to show (default: not to show),
        // unless already completed (unlocked)
        if (!ShowHiddenAchievements)
        {
            achs = achs.Where(a => !a.IsHidden || a.IsCompleted);
        }

        if (!string.IsNullOrEmpty(query))
        {
            achs = achs.Where(a =>
                a.SearchBlob.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var a in achs.OrderByDescending(a => a.IsCompleted).ThenByDescending(a => a.ProgressPercent))
        {
            FilteredAchievements.Add(a);
        }
    }

    private void FilterDropCounters()
    {
        if (Profile == null)
        {
            FilteredDropCounters = EmptyDropList;
            DropCountersSummary = string.Empty;
            HasDropCountersBanner = false;
            DropCountersBannerMessage = string.Empty;
            ImminentDropsCount = 0;
            return;
        }

        ImminentDropsCount = Profile.DropCounters.Count(d => d.IsPrimaryForCounterKey && d.IsImminent);

        // Status banner for legacy player data or NoPseudoDrops modifier
        var notices = new List<string>(3);
        if (Profile.PlayerDataVersion > 0 && Profile.PlayerDataVersion < 34)
        {
            notices.Add($"⚠ Character saved by an older Valheim version (PlayerData v{Profile.PlayerDataVersion} < v34). Load & save in Valheim 1.0.20+ to persist active drop counters.");
        }
        if (Profile.HasNoPseudoDropsWorldKey)
        {
            notices.Add("⚠ World modifier 'NoPseudoDrops' recorded in world keys — deterministic drop counters are disabled while playing on worlds with that modifier.");
        }
        if (Profile.UnknownDropCountersCount > 0)
        {
            notices.Add($"ℹ {Profile.UnknownDropCountersCount} custom/modded counter key(s) present in save file.");
        }

        DropCountersBannerMessage = string.Join("  •  ", notices);
        HasDropCountersBanner = notices.Count > 0;

        var activeCategories = BuildActiveCategorySet(DropCategoryChips, out int activeCount);
        if (activeCount == 0)
        {
            FilteredDropCounters = EmptyDropList;
            DropCountersSummary = $"0 shown • {Profile.ActiveDropCountersCount} saved counters • {Profile.GuaranteedNextKillDropsCount} next-kill guaranteed";
            DropCountersFilterResetRequested?.Invoke();
            return;
        }

        IEnumerable<DropCounterItem> items = GroupDropCountersByItem ? Profile.GroupedDropCounters : Profile.DropCounters;

        // Scope filter
        if (GroupDropCountersByItem)
        {
            items = SelectedDropScope switch
            {
                "Active Counters (Unique)" => items.Where(d => d.Tiers.Any(t => t.IsStarted && t.IsPrimaryForCounterKey)),
                "Active Counters (All Creatures)" => items.Where(d => d.Tiers.Any(t => t.IsStarted)),
                "Guaranteed Next Kill" => items.Where(d => d.Tiers.Any(t => t.IsNextKillGuaranteed && t.IsPrimaryForCounterKey)),
                "Guaranteed (All Creatures)" => items.Where(d => d.Tiers.Any(t => t.IsNextKillGuaranteed)),
                "Imminent (≤ 5 Kills)" => items.Where(d => d.Tiers.Any(t => t.IsImminent && t.IsPrimaryForCounterKey)),
                "Imminent (All Creatures)" => items.Where(d => d.Tiers.Any(t => t.IsImminent)),
                "Unstarted Only" => items.Where(d => d.Tiers.All(t => !t.IsStarted)),
                _ => items
            };

            // Star filter
            if (SelectedDropStarFilter == "0★ Base") items = items.Where(d => d.Tiers.Any(t => t.Stars == 0));
            else if (SelectedDropStarFilter == "1★") items = items.Where(d => d.Tiers.Any(t => t.Stars == 1));
            else if (SelectedDropStarFilter == "2★") items = items.Where(d => d.Tiers.Any(t => t.Stars == 2));
        }
        else
        {
            items = SelectedDropScope switch
            {
                "Active Counters (Unique)" => items.Where(d => d.IsStarted && d.IsPrimaryForCounterKey),
                "Active Counters (All Creatures)" => items.Where(d => d.IsStarted),
                "Guaranteed Next Kill" => items.Where(d => d.IsNextKillGuaranteed && d.IsPrimaryForCounterKey),
                "Guaranteed (All Creatures)" => items.Where(d => d.IsNextKillGuaranteed),
                "Imminent (≤ 5 Kills)" => items.Where(d => d.IsImminent && d.IsPrimaryForCounterKey),
                "Imminent (All Creatures)" => items.Where(d => d.IsImminent),
                "Unstarted Only" => items.Where(d => !d.IsStarted && d.IsPrimaryForCounterKey),
                _ => items
            };

            // Star filter
            if (SelectedDropStarFilter == "0★ Base") items = items.Where(d => d.Stars == 0);
            else if (SelectedDropStarFilter == "1★") items = items.Where(d => d.Stars == 1);
            else if (SelectedDropStarFilter == "2★") items = items.Where(d => d.Stars == 2);
        }

        // Biome filter
        if (SelectedDropBiomeFilter != "All Biomes")
        {
            items = items.Where(d => d.Biome.Equals(SelectedDropBiomeFilter, StringComparison.OrdinalIgnoreCase));
        }

        // Category chip filter
        if (activeCategories != null)
        {
            items = items.Where(d => activeCategories.Contains(d.Category));
        }

        // Search & dot-notation filter
        string query = DropSearchQuery.Trim();
        if (query.Length > 0)
        {
            items = items.Where(d => DropCounterService.MatchesQuery(d, query));
        }

        // Sorting
        if (GroupDropCountersByItem)
        {
            items = SelectedDropSort switch
            {
                "Drop Chance: Lowest First" => items.OrderBy(d => d.Tiers.Min(t => t.FinalChance)).ThenBy(d => d.BestKillsRemaining).ThenBy(d => d.ItemName),
                "Drop Chance: Highest First" => items.OrderByDescending(d => d.Tiers.Max(t => t.FinalChance)).ThenBy(d => d.BestKillsRemaining).ThenBy(d => d.ItemName),
                "Longest Max Gap" => items.OrderByDescending(d => d.LongestGap).ThenBy(d => d.BestKillsRemaining).ThenBy(d => d.ItemName),
                "Biome Progression" => items.OrderBy(d => d.BiomeOrder).ThenByDescending(d => d.HasStarted).ThenBy(d => d.BestKillsRemaining).ThenBy(d => d.CreatureName),
                "Item Name (A - Z)" => items.OrderBy(d => d.ItemName).ThenBy(d => d.CreatureName),
                "Creature Name (A - Z)" => items.OrderBy(d => d.CreatureName).ThenBy(d => d.ItemName),
                _ => items
                    .OrderByDescending(d => d.HasNextKill)
                    .ThenByDescending(d => d.HasImminent)
                    .ThenByDescending(d => d.HasStarted)
                    .ThenBy(d => d.BestKillsRemaining)
                    .ThenBy(d => d.BiomeOrder)
                    .ThenBy(d => d.ItemName)
                    .ThenBy(d => d.CreatureName)
            };
        }
        else
        {
            items = SelectedDropSort switch
            {
                "Drop Chance: Lowest First" => items.OrderBy(d => d.FinalChance).ThenBy(d => d.KillsRemaining).ThenBy(d => d.ItemName),
                "Drop Chance: Highest First" => items.OrderByDescending(d => d.FinalChance).ThenBy(d => d.KillsRemaining).ThenBy(d => d.ItemName),
                "Longest Max Gap" => items.OrderByDescending(d => d.LongestGap).ThenBy(d => d.KillsRemaining).ThenBy(d => d.ItemName),
                "Biome Progression" => items.OrderBy(d => d.BiomeOrder).ThenByDescending(d => d.IsStarted).ThenBy(d => d.KillsRemaining).ThenBy(d => d.CreatureName),
                "Item Name (A - Z)" => items.OrderBy(d => d.ItemName).ThenBy(d => d.CreatureName).ThenBy(d => d.Stars),
                "Creature Name (A - Z)" => items.OrderBy(d => d.CreatureName).ThenBy(d => d.Stars).ThenBy(d => d.ItemName),
                _ => items
                    .OrderByDescending(d => d.IsStarted)
                    .ThenBy(d => d.KillsRemaining)
                    .ThenBy(d => d.BiomeOrder)
                    .ThenBy(d => d.ItemName)
                    .ThenBy(d => d.CreatureName)
            };
        }

        var resultList = items.ToList();
        FilteredDropCounters = resultList;
        DropCountersSummary = GroupDropCountersByItem
            ? $"{resultList.Count} drop items ({resultList.Sum(r => r.Tiers.Count)} star tiers) • {Profile.ActiveDropCountersCount} saved counters • {Profile.GuaranteedNextKillDropsCount} next-kill guaranteed"
            : $"{resultList.Count} shown • {Profile.ActiveDropCountersCount} saved counters • {Profile.GuaranteedNextKillDropsCount} next-kill guaranteed";
        DropCountersFilterResetRequested?.Invoke();
    }

    private void FilterCompendium()
    {
        if (Profile == null) return;

        // Refresh dynamic runestone category list
        var desiredCats = new List<string> { "All" };
        desiredCats.AddRange(Profile.KnownRunestones
            .Select(r => r.Category)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c));

        if (!RunestoneCategories.SequenceEqual(desiredCats))
        {
            string prevCat = SelectedRunestoneCategory;
            RunestoneCategories.Clear();
            foreach (var c in desiredCats) RunestoneCategories.Add(c);
            if (!RunestoneCategories.Contains(prevCat))
            {
                SelectedRunestoneCategory = "All";
            }
        }

        FilteredRunestones.Clear();
        FilteredTutorials.Clear();

        string query = CompendiumSearchQuery.Trim();

        var runes = Profile.KnownRunestones.AsEnumerable();
        var tuts = Profile.KnownTutorials.AsEnumerable();

        if (!string.IsNullOrEmpty(SelectedRunestoneCategory) && SelectedRunestoneCategory != "All")
        {
            runes = runes.Where(r => r.Category.Equals(SelectedRunestoneCategory, StringComparison.OrdinalIgnoreCase));
        }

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

        LoreTextSummary = $"{Profile.KnownRunestones.Count} Runestones • {Profile.KnownTutorials.Count} Raven Tutorials";
        FilterCompendiumTracker();
    }

    private void FilterCompendiumTracker()
    {
        if (Profile == null) return;

        string query = CompendiumTrackerSearchQuery.Trim();

        // 1. Trophies Checklist (canonical ValheimGameData list + Compendium.Trophies + ItemPickups)
        FilteredCompendiumTrophies.Clear();
        var gd = ValheimGameData.Instance;
        var ownedTrophies = new HashSet<string>(Profile.Compendium.Trophies, StringComparer.OrdinalIgnoreCase);
        var pickedUpTokens = Profile.ItemPickups;

        int collectedTrophies = 0;
        int totalTrophies = gd.Trophies.Count;
        var trophyItems = new List<CompendiumTrophyItem>(totalTrophies);

        foreach (var t in gd.Trophies)
        {
            string prefabGuess = t.Token.Replace("$item_trophy_", "Trophy", StringComparison.OrdinalIgnoreCase).Replace("_", "");
            bool isCollected =
                (pickedUpTokens.TryGetValue(t.Token, out float cnt) && cnt > 0) ||
                ownedTrophies.Contains(t.Token) ||
                ownedTrophies.Any(ot => ot.Equals(prefabGuess, StringComparison.OrdinalIgnoreCase) ||
                                        ItemDatabase.Instance.Localize(ot, ot).Equals(t.Name, StringComparison.OrdinalIgnoreCase));

            if (isCollected) collectedTrophies++;

            trophyItems.Add(new CompendiumTrophyItem
            {
                Name = t.Name,
                Biome = t.Biome,
                Token = t.Token,
                IsCollected = isCollected
            });
        }

        TrophyCompletionPercent = totalTrophies > 0 ? (int)Math.Round(collectedTrophies * 100.0 / totalTrophies) : 0;
        TrophySummary = $"{collectedTrophies} / {totalTrophies} Collected ({TrophyCompletionPercent}%)";

        var filteredTrophies = string.IsNullOrEmpty(query)
            ? trophyItems
            : trophyItems.Where(t =>
                t.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                t.Biome.Contains(query, StringComparison.OrdinalIgnoreCase));

        foreach (var item in filteredTrophies
            .OrderByDescending(t => t.IsCollected)
            .ThenBy(t => gd.GetBiomeRank(t.Biome))
            .ThenBy(t => t.Name))
        {
            FilteredCompendiumTrophies.Add(item);
        }

        // 2. Biomes & Milestones
        CompendiumBiomes.Clear();
        var visitedBiomes = new HashSet<string>(Profile.Compendium.KnownBiomes, StringComparer.OrdinalIgnoreCase);
        string[] canonicalBiomes = ["Meadows", "Black Forest", "Swamp", "Mountain", "Plains", "Ocean", "Mistlands", "Ashlands", "Deep North"];
        int visitedCount = 0;
        foreach (var b in canonicalBiomes)
        {
            bool visited = visitedBiomes.Contains(b) || visitedBiomes.Contains(b.Replace(" ", ""));
            if (visited) visitedCount++;
            CompendiumBiomes.Add(new CompendiumBiomeItem { Name = b, IsVisited = visited });
        }
        BiomeSummary = $"{visitedCount} / {canonicalBiomes.Length} Biomes Visited • {Profile.KnownWorldKeys.Count} World Keys";

        CompendiumMilestones.Clear();
        var milestones = Profile.KnownWorldKeys.Keys
            .Concat(Profile.Compendium.Uniques)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(k => new CompendiumEntryItem
            {
                Name = FormatCompendiumKey(k),
                RawKey = k,
                Kind = "Milestone"
            })
            .OrderBy(m => m.Name);

        foreach (var m in milestones)
        {
            if (string.IsNullOrEmpty(query) || m.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || m.RawKey.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                CompendiumMilestones.Add(m);
            }
        }

        // 3. Known Materials & Recipes
        FilteredCompendiumEntries.Clear();
        var allEntries = new List<CompendiumEntryItem>();
        foreach (var mat in Profile.Compendium.KnownMaterials)
        {
            string loc = ItemDatabase.Instance.Localize(mat, FormatCompendiumKey(mat));
            allEntries.Add(new CompendiumEntryItem { Name = loc, RawKey = mat, Kind = "Material" });
        }
        foreach (var rec in Profile.Compendium.KnownRecipes)
        {
            string loc = ItemDatabase.Instance.Localize(rec, FormatCompendiumKey(rec));
            allEntries.Add(new CompendiumEntryItem { Name = loc, RawKey = rec, Kind = "Recipe" });
        }

        MaterialsRecipesSummary = $"{Profile.Compendium.KnownMaterials.Count} Materials • {Profile.Compendium.KnownRecipes.Count} Recipes";

        var filteredEntries = string.IsNullOrEmpty(query)
            ? allEntries
            : allEntries.Where(e =>
                e.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                e.RawKey.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                e.Kind.Contains(query, StringComparison.OrdinalIgnoreCase));

        foreach (var e in filteredEntries.OrderBy(e => e.Kind).ThenBy(e => e.Name))
        {
            FilteredCompendiumEntries.Add(e);
        }
    }

    private static string FormatCompendiumKey(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        string cleaned = raw
            .Replace("$item_", "", StringComparison.OrdinalIgnoreCase)
            .Replace("$piece_", "", StringComparison.OrdinalIgnoreCase)
            .Replace("$", "")
            .Replace("_", " ")
            .Trim();
        if (cleaned.Length == 0) return raw;
        return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(cleaned.ToLowerInvariant());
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

        RefreshMapMarkers();
    }

    private void UpdateCurrentWorldMap()
    {
        if (SelectedWorld == null || SelectedWorld.MapData == null)
        {
            CurrentWorldMapBitmap = null;
            VisibleMapMarkers.Clear();
            return;
        }

        // Render map bitmap (check if cached with same includeOthers setting)
        if (SelectedWorld.CachedMapBitmap == null || SelectedWorld.CachedIncludeOthers != ShowCartographyExploration)
        {
            SelectedWorld.CachedMapBitmap = WorldMapRenderer.Render(SelectedWorld.MapData, ShowCartographyExploration);
            SelectedWorld.CachedIncludeOthers = ShowCartographyExploration;
        }

        CurrentWorldMapBitmap = SelectedWorld.CachedMapBitmap;
        RefreshMapMarkers();
    }

    private void RefreshMapMarkers()
    {
        VisibleMapMarkers.Clear();
        if (SelectedWorld == null) return;

        // Key Points (Spawn, Logout, Death, Home)
        if (ShowKeyPointsOnCanvas)
        {
            if (SelectedWorld.HasCustomSpawn)
            {
                var marker = WorldMapMarkerItem.CreateKeyPoint(
                    "Spawn", "Bed Spawn Point", "🛏️", SelectedWorld.SpawnPoint,
                    "#1E3A2F", "#10B981", "#34D399");
                marker.SelectCommand = SelectMarkerCommand;
                marker.MarkerScaleTransform = MarkerScaleTransform;
                VisibleMapMarkers.Add(marker);
            }

            if (SelectedWorld.HasLogoutPoint)
            {
                var marker = WorldMapMarkerItem.CreateKeyPoint(
                    "Logout", "Last Logout Location", "🚪", SelectedWorld.LogoutPoint,
                    "#1E293B", "#38BDF8", "#7DD3FC");
                marker.SelectCommand = SelectMarkerCommand;
                marker.MarkerScaleTransform = MarkerScaleTransform;
                VisibleMapMarkers.Add(marker);
            }

            if (SelectedWorld.HasDeathPoint)
            {
                var marker = WorldMapMarkerItem.CreateKeyPoint(
                    "Death", "Grave / Death Location", "💀", SelectedWorld.DeathPoint,
                    "#3A1E1E", "#EF4444", "#F87171");
                marker.SelectCommand = SelectMarkerCommand;
                marker.MarkerScaleTransform = MarkerScaleTransform;
                VisibleMapMarkers.Add(marker);
            }

            if (SelectedWorld.HomePoint != (0f, 0f, 0f))
            {
                var marker = WorldMapMarkerItem.CreateKeyPoint(
                    "Home", "Waystone / Home Location", "🏠", SelectedWorld.HomePoint,
                    "#2E1F3D", "#A855F7", "#C084FC");
                marker.SelectCommand = SelectMarkerCommand;
                marker.MarkerScaleTransform = MarkerScaleTransform;
                VisibleMapMarkers.Add(marker);
            }
        }

        // Map Pins
        if (ShowMapPinsOnCanvas && SelectedWorld.Pins.Count > 0)
        {
            IEnumerable<MapPinRecord> pinsToShow = FilteredWorldPins.Count > 0
                ? FilteredWorldPins
                : SelectedWorld.Pins;
            foreach (var pin in pinsToShow)
            {
                var marker = WorldMapMarkerItem.FromPin(pin);
                marker.SelectCommand = SelectMarkerCommand;
                marker.MarkerScaleTransform = MarkerScaleTransform;
                VisibleMapMarkers.Add(marker);
            }
        }
    }

    [RelayCommand]
    private void SetWorldViewMode(string mode)
    {
        SelectedWorldViewMode = mode;
    }

    [RelayCommand]
    private void PickMapCoordinate(object? param)
    {
        if (param is ValueTuple<float, float> coords)
        {
            SelectedMapPoint = SelectedMapPoint.FromWorldCoords(coords.Item1, 0f, coords.Item2, SelectedWorld);
        }
        else if (param is (float x, float z))
        {
            SelectedMapPoint = SelectedMapPoint.FromWorldCoords(x, 0f, z, SelectedWorld);
        }
    }

    [RelayCommand]
    private void SelectMarker(WorldMapMarkerItem? marker)
    {
        if (marker == null) return;
        SelectedMapPoint = SelectedMapPoint.FromMarker(marker, SelectedWorld);
        if (marker.AssociatedPin != null)
        {
            SelectedPin = marker.AssociatedPin;
        }
        CenterMapRequested?.Invoke(marker.WorldPos.X, marker.WorldPos.Z);
    }

    [RelayCommand]
    private void SelectPinItem(MapPinRecord? pin)
    {
        if (pin == null) return;
        SelectedPin = pin;
    }

    [RelayCommand]
    private void ClearSelectedPoint()
    {
        SelectedMapPoint = null;
        SelectedPin = null;
    }

    [RelayCommand]
    private void CenterSelectedPoint()
    {
        if (SelectedMapPoint != null)
        {
            CenterMapRequested?.Invoke(SelectedMapPoint.WorldPos.X, SelectedMapPoint.WorldPos.Z);
        }
    }

    private void InitializeBuildCatalog()
    {
        _allBuildPieces.Clear();
        foreach (var raw in ValheimGameData.Instance.BuildPieces)
        {
            var ingredients = raw.Resources
                .Select(r => new BuildIngredientDef(r.Token, r.Name, r.Amount, r.Biome, r.NonTeleportable, r.Prefabs))
                .ToArray();

            _allBuildPieces.Add(new BuildPieceItem(
                raw.Id,
                raw.Token,
                raw.Name,
                raw.Tool,
                raw.Category,
                raw.Station,
                raw.Biome,
                raw.IsSeasonal,
                ingredients,
                AddBuildPieceByAmount));
        }
    }

    private static int GetBuildCategorySortOrder(string cat) => cat switch
    {
        "Building" => 1,
        "Heavy Build" => 2,
        "Crafting" => 3,
        "Furniture" => 4,
        "Misc" => 5,
        "Farming & Terrain" => 6,
        "Feasts & Platters" => 7,
        _ => 8
    };

    private void RefreshBuildPieceCharacterStatus()
    {
        if (Profile == null)
        {
            foreach (var piece in _allBuildPieces)
            {
                piece.HasCharacterStatus = false;
                piece.IsUnlocked = false;
                piece.BuiltCount = 0;
                piece.HasBuiltCountTracking = false;
            }
            FilterBuildPieces();
            return;
        }

        var knownMaterials = new HashSet<string>(Profile.Compendium.KnownMaterials, StringComparer.OrdinalIgnoreCase);
        var itemPickups = Profile.ItemPickups;
        var piecesPlaced = Profile.PiecesPlaced;
        bool hasBuiltTracking = Profile.SaveVersion >= 46 || piecesPlaced.Count > 0;

        bool IsMaterialKnown(BuildIngredientDef ing)
        {
            if (knownMaterials.Contains(ing.Token) || knownMaterials.Contains(ing.Name))
            {
                return true;
            }
            if (itemPickups.TryGetValue(ing.Token, out float picked) && picked > 0)
            {
                return true;
            }
            for (int i = 0; i < ing.Prefabs.Count; i++)
            {
                if (knownMaterials.Contains(ing.Prefabs[i]))
                {
                    return true;
                }
            }
            return false;
        }

        foreach (var piece in _allBuildPieces)
        {
            int builtCount = piecesPlaced.TryGetValue(piece.Token, out float rawCount)
                ? (int)Math.Round(rawCount)
                : 0;

            bool unlocked = builtCount > 0 || piece.Resources.Count == 0 || piece.Resources.All(IsMaterialKnown);

            piece.HasCharacterStatus = true;
            piece.HasBuiltCountTracking = hasBuiltTracking;
            piece.BuiltCount = builtCount;
            piece.IsUnlocked = unlocked;
        }

        FilterBuildPieces();
    }

    private void FilterBuildPieces()
    {
        var activeCategories = BuildActiveCategorySet(BuildCategoryChips, out int activeCount);
        if (activeCount == 0)
        {
            FilteredBuildPieces = EmptyBuildPieceList;
            BuildCatalogSummary = $"0 of {_allBuildPieces.Count} pieces shown";
            return;
        }

        IEnumerable<BuildPieceItem> queryItems = _allBuildPieces;

        if (activeCategories != null)
        {
            queryItems = queryItems.Where(p => activeCategories.Contains(p.Category));
        }

        if (SelectedBuildTool != "All Tools")
        {
            queryItems = queryItems.Where(p => p.Tool.Equals(SelectedBuildTool, StringComparison.OrdinalIgnoreCase));
        }

        if (SelectedBuildStation != "All Stations")
        {
            queryItems = queryItems.Where(p => p.StationDisplay.Equals(SelectedBuildStation, StringComparison.OrdinalIgnoreCase));
        }

        if (SelectedBuildBiome != "All Biomes")
        {
            queryItems = queryItems.Where(p => p.Biome.Equals(SelectedBuildBiome, StringComparison.OrdinalIgnoreCase));
        }

        if (Profile != null && SelectedBuildStatus != "All Statuses")
        {
            queryItems = SelectedBuildStatus switch
            {
                "Unlocked Only" => queryItems.Where(p => p.IsUnlocked),
                "Locked Only" => queryItems.Where(p => !p.IsUnlocked),
                "Built Before" => queryItems.Where(p => p.HasBeenBuilt),
                "Unlocked (Not Built)" => queryItems.Where(p => p.IsUnlocked && !p.HasBeenBuilt),
                _ => queryItems
            };
        }

        string normQuery = BuildPieceItem.NormalizeSearch(BuildSearchQuery);
        if (normQuery.Length > 0)
        {
            string[]? tokens = normQuery.Contains(' ')
                ? normQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                : null;
            if (tokens is { Length: <= 1 })
            {
                tokens = null;
            }

            queryItems = queryItems.Where(p => p.MatchesQuery(normQuery, tokens));
        }

        var gameData = ValheimGameData.Instance;
        queryItems = SelectedBuildSort switch
        {
            "Name (A - Z)" => queryItems.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase),
            "Biome Progression" => queryItems
                .OrderBy(p => gameData.GetBiomeRank(p.Biome))
                .ThenBy(p => GetBuildCategorySortOrder(p.Category))
                .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase),
            "Selected First" => queryItems
                .OrderByDescending(p => p.IsSelectedInList)
                .ThenByDescending(p => p.SelectedQuantity)
                .ThenBy(p => GetBuildCategorySortOrder(p.Category))
                .ThenBy(p => gameData.GetBiomeRank(p.Biome))
                .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase),
            _ => queryItems
                .OrderBy(p => GetBuildCategorySortOrder(p.Category))
                .ThenBy(p => gameData.GetBiomeRank(p.Biome))
                .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
        };

        var result = queryItems.ToList();
        FilteredBuildPieces = result;
        BuildCatalogSummary = $"{result.Count} of {_allBuildPieces.Count} pieces";
    }

    public void AddBuildPieceByAmount(BuildPieceItem piece, int amount)
    {
        if (amount <= 0) return;

        if (_selectedBuildById.TryGetValue(piece.Id, out var existing))
        {
            existing.Quantity = Math.Min(99999, existing.Quantity + amount);
        }
        else
        {
            var entry = new SelectedBuildPieceEntry(
                piece,
                amount,
                RecalculateBuildResources,
                RemoveSelectedBuildEntry,
                AddStationByName);
            _selectedBuildById[piece.Id] = entry;
            SelectedBuildPieces.Add(entry);
            OnPropertyChanged(nameof(HasSelectedBuildPieces));
            OnPropertyChanged(nameof(HasNoSelectedBuildPieces));
            RecalculateBuildResources();
        }

        if (SelectedBuildSort == "Selected First")
        {
            FilterBuildPieces();
        }
    }

    public void RemoveSelectedBuildEntry(SelectedBuildPieceEntry entry)
    {
        entry.Piece.SelectedQuantity = 0;
        _selectedBuildById.Remove(entry.Piece.Id);
        SelectedBuildPieces.Remove(entry);
        OnPropertyChanged(nameof(HasSelectedBuildPieces));
        OnPropertyChanged(nameof(HasNoSelectedBuildPieces));
        RecalculateBuildResources();

        if (SelectedBuildSort == "Selected First")
        {
            FilterBuildPieces();
        }
    }

    [RelayCommand]
    public void ClearSelectedBuildPieces()
    {
        if (SelectedBuildPieces.Count == 0) return;

        foreach (var entry in SelectedBuildPieces)
        {
            entry.Piece.SelectedQuantity = 0;
        }

        _selectedBuildById.Clear();
        SelectedBuildPieces.Clear();
        CopyBuildListNotice = string.Empty;
        OnPropertyChanged(nameof(HasSelectedBuildPieces));
        OnPropertyChanged(nameof(HasNoSelectedBuildPieces));
        RecalculateBuildResources();

        if (SelectedBuildSort == "Selected First")
        {
            FilterBuildPieces();
        }
    }

    private void InitializeSavedBuildPlans()
    {
        SavedBuildPlans.Clear();
        var loaded = BuildPlanStorageService.Instance.LoadSavedPlans();
        foreach (var p in loaded)
        {
            SavedBuildPlans.Add(p);
        }
        SelectedBuildPlan = SavedBuildPlans.FirstOrDefault();
        HasSavedPlans = SavedBuildPlans.Count > 0;
        if (SelectedBuildPlan != null)
        {
            NewPlanName = SelectedBuildPlan.Name;
        }
    }

    partial void OnSelectedBuildPlanChanged(SavedBuildPlan? value)
    {
        if (value != null && !string.IsNullOrWhiteSpace(value.Name))
        {
            NewPlanName = value.Name;
        }
    }

    [RelayCommand]
    public void SaveCurrentPlan()
    {
        if (SelectedBuildPieces.Count == 0)
        {
            FlashSavedPlanNotice("⚠ Select pieces before saving");
            return;
        }

        string name = NewPlanName.Trim();
        if (string.IsNullOrEmpty(name))
        {
            name = SelectedBuildPlan != null && !string.IsNullOrWhiteSpace(SelectedBuildPlan.Name)
                ? SelectedBuildPlan.Name
                : $"Build Plan {DateTime.Now:yyyy-MM-dd HH:mm}";
            NewPlanName = name;
        }

        var items = SelectedBuildPieces
            .Select(e => new SavedBuildPieceRecord
            {
                PieceId = e.Piece.Id,
                Quantity = e.Quantity
            })
            .ToList();

        var existing = SavedBuildPlans.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            existing.Items = items;
            existing.LastModified = DateTime.Now;
            existing.NotifyItemsChanged();
            SelectedBuildPlan = existing;
            FlashSavedPlanNotice($"✓ Updated \"{existing.Name}\" ({existing.TotalPieces:N0} pcs)");
        }
        else
        {
            var newPlan = new SavedBuildPlan
            {
                Name = name,
                CreatedAt = DateTime.Now,
                LastModified = DateTime.Now,
                Items = items
            };
            SavedBuildPlans.Insert(0, newPlan);
            SelectedBuildPlan = newPlan;
            HasSavedPlans = true;
            FlashSavedPlanNotice($"✓ Saved \"{newPlan.Name}\" ({newPlan.TotalPieces:N0} pcs)");
        }

        BuildPlanStorageService.Instance.SavePlans(SavedBuildPlans);
    }

    [RelayCommand]
    public void LoadSelectedPlan()
    {
        if (SelectedBuildPlan == null)
        {
            FlashSavedPlanNotice("⚠ No plan selected");
            return;
        }

        LoadPlanInternal(SelectedBuildPlan, append: false);
        FlashSavedPlanNotice($"✓ Loaded \"{SelectedBuildPlan.Name}\" ({SelectedBuildPlan.TotalPieces:N0} pcs)");
    }

    [RelayCommand]
    public void AppendSelectedPlan()
    {
        if (SelectedBuildPlan == null)
        {
            FlashSavedPlanNotice("⚠ No plan selected");
            return;
        }

        LoadPlanInternal(SelectedBuildPlan, append: true);
        FlashSavedPlanNotice($"✓ Added \"{SelectedBuildPlan.Name}\"");
    }

    private void LoadPlanInternal(SavedBuildPlan plan, bool append)
    {
        if (!append)
        {
            ClearSelectedBuildPieces();
        }

        foreach (var item in plan.Items)
        {
            var piece = _allBuildPieces.FirstOrDefault(p => p.Id.Equals(item.PieceId, StringComparison.OrdinalIgnoreCase));
            if (piece != null)
            {
                AddBuildPieceByAmount(piece, item.Quantity);
            }
        }

        NewPlanName = plan.Name;
    }

    [RelayCommand]
    public void DeleteSelectedPlan()
    {
        if (SelectedBuildPlan == null) return;

        string name = SelectedBuildPlan.Name;
        SavedBuildPlans.Remove(SelectedBuildPlan);
        SelectedBuildPlan = SavedBuildPlans.FirstOrDefault();
        HasSavedPlans = SavedBuildPlans.Count > 0;
        BuildPlanStorageService.Instance.SavePlans(SavedBuildPlans);
        FlashSavedPlanNotice($"✓ Deleted \"{name}\"");
    }

    public string ExportCurrentPlanJson()
    {
        var planToExport = SelectedBuildPlan;
        if (planToExport == null || SelectedBuildPieces.Count > 0)
        {
            string name = !string.IsNullOrWhiteSpace(NewPlanName)
                ? NewPlanName.Trim()
                : (planToExport?.Name ?? "Valheim Build Plan");

            planToExport = new SavedBuildPlan
            {
                Name = name,
                CreatedAt = DateTime.Now,
                LastModified = DateTime.Now,
                Items = SelectedBuildPieces.Select(e => new SavedBuildPieceRecord
                {
                    PieceId = e.Piece.Id,
                    Quantity = e.Quantity
                }).ToList()
            };
        }

        return BuildPlanStorageService.SerializePlan(planToExport);
    }

    public bool ImportPlanFromJson(string json)
    {
        var plan = BuildPlanStorageService.DeserializePlan(json);
        if (plan == null || plan.Items == null || plan.Items.Count == 0)
        {
            FlashSavedPlanNotice("⚠ Invalid build plan JSON");
            return false;
        }

        var existing = SavedBuildPlans.FirstOrDefault(p => p.Name.Equals(plan.Name, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            existing.Items = plan.Items;
            existing.LastModified = DateTime.Now;
            existing.NotifyItemsChanged();
            SelectedBuildPlan = existing;
        }
        else
        {
            SavedBuildPlans.Insert(0, plan);
            SelectedBuildPlan = plan;
            HasSavedPlans = true;
        }

        BuildPlanStorageService.Instance.SavePlans(SavedBuildPlans);
        LoadPlanInternal(plan, append: false);
        FlashSavedPlanNotice($"✓ Imported \"{plan.Name}\" ({plan.TotalPieces:N0} pcs)");
        return true;
    }

    private async void FlashSavedPlanNotice(string message)
    {
        SavedPlanStatusNotice = message;
        await Task.Delay(3000);
        if (SavedPlanStatusNotice == message)
        {
            SavedPlanStatusNotice = string.Empty;
        }
    }


    public void AddStationByName(string stationName)
    {
        if (string.IsNullOrEmpty(stationName)) return;
        if (BuildStationRegistry.StationNameToPieceId.TryGetValue(stationName, out var pieceId))
        {
            var piece = _allBuildPieces.FirstOrDefault(p => p.Id.Equals(pieceId, StringComparison.OrdinalIgnoreCase));
            if (piece != null)
            {
                AddBuildPieceByAmount(piece, 1);
            }
        }
    }

    [RelayCommand]
    public void AddMissingStation(MissingStationItem? item)
    {
        if (item != null)
        {
            AddBuildPieceByAmount(item.StationPiece, 1);
        }
    }

    [RelayCommand]
    public void AddAllMissingStations()
    {
        var items = MissingStations.ToList();
        foreach (var item in items)
        {
            AddBuildPieceByAmount(item.StationPiece, 1);
        }
    }

    public void AddAllMissingUpgrades(StationUpgradeGroup group)
    {
        foreach (var upg in group.Upgrades)
        {
            if (!_selectedBuildById.ContainsKey(upg.UpgradePiece.Id))
            {
                AddBuildPieceByAmount(upg.UpgradePiece, 1);
            }
        }
    }

    private sealed class ResourceAccumulator
    {
        public required BuildIngredientDef Def { get; init; }
        public long TotalAmount { get; set; }
        public List<(string PieceName, int PieceQty, long Amount)> Contributors { get; } = new();
    }

    private void RecalculateBuildResources()
    {
        BuildSelectedTypesCount = SelectedBuildPieces.Count;
        if (SelectedBuildPieces.Count == 0)
        {
            BuildTotalPiecesCount = 0;
            BuildUniqueResourcesCount = 0;
            BuildTotalResourceUnitsCount = 0;
            BuildNoPortalCount = 0;
            OnPropertyChanged(nameof(HasBuildNoPortalItems));
            BuildStationsSummary = "None";
            BuildBagCoverageSummary = Profile != null
                ? $"Comparing with {Profile.Name}'s bag"
                : "No character loaded";
            MissingStations.Clear();
            HasMissingStations = false;
            MissingStationsSummary = string.Empty;
            ActiveStationUpgradeGroups.Clear();
            HasStationUpgradeGroups = false;
            TotalBuildResources = EmptyBuildResourceList;
            return;
        }

        long totalPieces = 0;
        var stations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var byToken = new Dictionary<string, ResourceAccumulator>(StringComparer.OrdinalIgnoreCase);

        // Track missing required stations and station upgrades
        MissingStations.Clear();
        ActiveStationUpgradeGroups.Clear();

        var stationPiecesInList = new HashSet<string>(_selectedBuildById.Keys, StringComparer.OrdinalIgnoreCase);
        var requiredStationPieceCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in SelectedBuildPieces)
        {
            totalPieces += entry.Quantity;
            if (entry.Piece.HasStation)
            {
                string stName = entry.Piece.Station;
                stations.Add(stName);

                if (BuildStationRegistry.StationNameToPieceId.TryGetValue(stName, out var stPieceId))
                {
                    bool isStationInList = stationPiecesInList.Contains(stPieceId);
                    entry.NeedsStationPiece = !isStationInList;
                    entry.MissingStationName = isStationInList ? string.Empty : stName;

                    if (!isStationInList)
                    {
                        requiredStationPieceCounts[stName] = requiredStationPieceCounts.GetValueOrDefault(stName, 0) + 1;
                    }
                }
                else
                {
                    entry.NeedsStationPiece = false;
                    entry.MissingStationName = string.Empty;
                }
            }
            else
            {
                entry.NeedsStationPiece = false;
                entry.MissingStationName = string.Empty;
            }

            // Check if this piece is a crafting station that has upgrades
            if (BuildStationRegistry.StationPieceIdToUpgradePieceIds.TryGetValue(entry.Piece.Id, out var upgIds))
            {
                if (entry.UpgradeGroup == null)
                {
                    var options = new List<StationUpgradeOption>(upgIds.Length);
                    foreach (var upgId in upgIds)
                    {
                        var upgPiece = _allBuildPieces.FirstOrDefault(p => p.Id.Equals(upgId, StringComparison.OrdinalIgnoreCase));
                        if (upgPiece != null)
                        {
                            bool isInList = stationPiecesInList.Contains(upgId);
                            options.Add(new StationUpgradeOption(upgPiece, entry.Piece.Name, isInList, p => AddBuildPieceByAmount(p, 1)));
                        }
                    }

                    entry.UpgradeGroup = new StationUpgradeGroup(entry.Piece, options, AddAllMissingUpgrades);
                }
                else
                {
                    foreach (var opt in entry.UpgradeGroup.Upgrades)
                    {
                        opt.IsInSelectedList = stationPiecesInList.Contains(opt.UpgradePiece.Id);
                    }
                    entry.UpgradeGroup.RefreshCounts();
                }

                ActiveStationUpgradeGroups.Add(entry.UpgradeGroup);
            }
            else
            {
                entry.UpgradeGroup = null;
            }

            foreach (var ing in entry.Piece.Resources)
            {
                long subtotal = (long)ing.Amount * entry.Quantity;
                if (!byToken.TryGetValue(ing.Token, out var acc))
                {
                    acc = new ResourceAccumulator { Def = ing };
                    byToken[ing.Token] = acc;
                }
                acc.TotalAmount += subtotal;
                acc.Contributors.Add((entry.Piece.Name, entry.Quantity, subtotal));
            }
        }

        foreach (var (stName, reqCount) in requiredStationPieceCounts)
        {
            if (BuildStationRegistry.StationNameToPieceId.TryGetValue(stName, out var stPieceId))
            {
                var stPiece = _allBuildPieces.FirstOrDefault(p => p.Id.Equals(stPieceId, StringComparison.OrdinalIgnoreCase));
                if (stPiece != null)
                {
                    MissingStations.Add(new MissingStationItem
                    {
                        StationName = stName,
                        StationPiece = stPiece,
                        RequiredByPiecesCount = reqCount,
                        OnAddRequested = piece => AddBuildPieceByAmount(piece, 1)
                    });
                }
            }
        }

        HasMissingStations = MissingStations.Count > 0;
        HasStationUpgradeGroups = ActiveStationUpgradeGroups.Any(g => g.HasMissingUpgrades);

        if (HasMissingStations)
        {
            MissingStationsSummary = MissingStations.Count == 1
                ? $"⚠️ Missing Station: {MissingStations[0].StationName} is required by your build"
                : $"⚠️ Missing Stations: {string.Join(", ", MissingStations.Select(m => m.StationName))} are required by your build";
        }
        else
        {
            MissingStationsSummary = stations.Count > 0 ? "✓ All required stations included in build" : string.Empty;
        }

        BuildTotalPiecesCount = totalPieces;
        if (stations.Count > 0)
        {
            string listStr = string.Join(", ", stations.OrderBy(s => s, StringComparer.OrdinalIgnoreCase));
            BuildStationsSummary = HasMissingStations
                ? $"{listStr} ({MissingStations.Count} missing ⚠️)"
                : $"{listStr} (All in list ✓)";
        }
        else
        {
            BuildStationsSummary = "No Station Required";
        }

        // Build character inventory lookup if a character profile is loaded
        Dictionary<string, long>? invByPrefab = null;
        bool hasProfile = Profile != null;
        if (Profile != null)
        {
            invByPrefab = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            foreach (var invItem in Profile.Inventory)
            {
                if (string.IsNullOrEmpty(invItem.PrefabName)) continue;
                invByPrefab.TryGetValue(invItem.PrefabName, out long cur);
                invByPrefab[invItem.PrefabName] = cur + invItem.Stack;
            }
        }

        var totals = new List<BuildResourceTotalItem>(byToken.Count);
        long totalUnits = 0;
        int noPortalCount = 0;
        int readyInBagCount = 0;

        foreach (var acc in byToken.Values)
        {
            totalUnits += acc.TotalAmount;
            if (acc.Def.NonTeleportable)
            {
                noPortalCount++;
            }

            long inBag = 0;
            if (invByPrefab != null)
            {
                for (int i = 0; i < acc.Def.Prefabs.Count; i++)
                {
                    if (invByPrefab.TryGetValue(acc.Def.Prefabs[i], out long stackSum))
                    {
                        inBag += stackSum;
                    }
                }
            }

            if (hasProfile && inBag >= acc.TotalAmount)
            {
                readyInBagCount++;
            }

            var orderedContrib = acc.Contributors
                .OrderByDescending(c => c.Amount)
                .ThenBy(c => c.PieceName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            string contribSummary = orderedContrib.Count == 1
                ? $"{orderedContrib[0].PieceName} (×{orderedContrib[0].PieceQty:N0})"
                : $"{orderedContrib.Count} pieces • Top: {orderedContrib[0].PieceName} ({orderedContrib[0].Amount:N0})";

            var tipSb = new StringBuilder();
            tipSb.AppendLine($"{acc.Def.Name} — Total: {acc.TotalAmount:N0}");
            if (!string.IsNullOrEmpty(acc.Def.Biome))
            {
                tipSb.AppendLine($"Biome: {acc.Def.Biome}{(acc.Def.NonTeleportable ? "  •  🚫 Cannot Teleport" : "")}");
            }
            if (hasProfile)
            {
                long missing = Math.Max(0, acc.TotalAmount - inBag);
                tipSb.AppendLine($"In {Profile!.Name}'s Bag: {inBag:N0}  •  Still Needed: {missing:N0}");
            }
            tipSb.AppendLine();
            tipSb.AppendLine("Breakdown by selected piece:");
            foreach (var c in orderedContrib)
            {
                tipSb.AppendLine($"  • {c.PieceName} (×{c.PieceQty:N0}): {c.Amount:N0}");
            }

            totals.Add(new BuildResourceTotalItem
            {
                Token = acc.Def.Token,
                Name = acc.Def.Name,
                Biome = acc.Def.Biome,
                NonTeleportable = acc.Def.NonTeleportable,
                TotalAmount = acc.TotalAmount,
                HasProfileLoaded = hasProfile,
                InBagAmount = inBag,
                ContributorsSummary = contribSummary,
                ContributorsTooltip = tipSb.ToString().TrimEnd()
            });
        }

        var gameData = ValheimGameData.Instance;
        IEnumerable<BuildResourceTotalItem> sorted = SelectedBuildResourceSort switch
        {
            "Missing First" => totals
                .OrderByDescending(r => r.MissingAmount)
                .ThenByDescending(r => r.TotalAmount)
                .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase),
            "Biome Progression" => totals
                .OrderBy(r => gameData.GetBiomeRank(r.Biome))
                .ThenByDescending(r => r.TotalAmount)
                .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase),
            "Name (A - Z)" => totals
                .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase),
            _ => totals
                .OrderByDescending(r => r.TotalAmount)
                .ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
        };

        var sortedList = sorted.ToList();
        TotalBuildResources = sortedList;
        BuildUniqueResourcesCount = sortedList.Count;
        BuildTotalResourceUnitsCount = totalUnits;
        BuildNoPortalCount = noPortalCount;
        OnPropertyChanged(nameof(HasBuildNoPortalItems));

        BuildBagCoverageSummary = hasProfile
            ? $"{readyInBagCount} / {sortedList.Count} ready in bag"
            : "Load character to compare";
    }

    public string BuildShoppingListText()
    {
        if (SelectedBuildPieces.Count == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        sb.AppendLine("=== VALHEIM BUILD RESOURCE LIST ===");
        sb.AppendLine($"Selected Pieces ({BuildSelectedTypesCount} types, {BuildTotalPiecesCount:N0} total):");
        foreach (var entry in SelectedBuildPieces)
        {
            sb.AppendLine($"  - {entry.Piece.Name} x{entry.Quantity:N0}");
        }

        sb.AppendLine();
        sb.AppendLine($"Required Stations: {BuildStationsSummary}");
        sb.AppendLine();
        sb.AppendLine($"Total Resources ({BuildUniqueResourcesCount} materials, {BuildTotalResourceUnitsCount:N0} items):");
        foreach (var res in TotalBuildResources)
        {
            string portalTag = res.NonTeleportable ? " [No Portal]" : "";
            string bagTag = res.HasProfileLoaded
                ? (res.IsSatisfiedInBag ? $" (Have {res.InBagAmount:N0} in bag)" : $" (Have {res.InBagAmount:N0}, Need {res.MissingAmount:N0})")
                : "";
            sb.AppendLine($"  - {res.Name}: {res.TotalAmount:N0}{portalTag}{bagTag}");
        }

        return sb.ToString().TrimEnd();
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
        _statSearchDebounceTimer?.Stop();
    }
}
