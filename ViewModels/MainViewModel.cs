using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ValheimCharacterApp.Models;
using ValheimCharacterApp.Services;

namespace ValheimCharacterApp.ViewModels;

public sealed partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _windowTitle = "Valheim Character Vault";

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private ObservableCollection<CharacterFileService.CharacterFileEntry> _characterFiles = new();

    [ObservableProperty]
    private CharacterFileService.CharacterFileEntry? _selectedFile;

    [ObservableProperty]
    private CharacterProfile? _profile;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private int _selectedTabIndex;

    // Filters
    [ObservableProperty]
    private string _selectedItemCategory = "All";

    [ObservableProperty]
    private string _selectedSkillCategory = "All";

    [ObservableProperty]
    private string _selectedStatDifficulty = "All";

    [ObservableProperty]
    private string _selectedStatCategory = "All";

    [ObservableProperty]
    private InventoryItem? _selectedItem;

    // Filtered Collections for Views
    public ObservableCollection<InventoryItem> FilteredInventory { get; } = new();
    public ObservableCollection<InventoryItem> HotbarItems { get; } = new();
    public ObservableCollection<SkillItem> FilteredSkills { get; } = new();
    public ObservableCollection<StatItem> FilteredStats { get; } = new();
    public ObservableCollection<AchievementItem> FilteredAchievements { get; } = new();
    public ObservableCollection<WorldRecord> Worlds { get; } = new();
    public ObservableCollection<FoodBuff> ActiveFoods { get; } = new();

    // Equipment Paper-Doll Slots
    [ObservableProperty] private InventoryItem? _equippedHelmet;
    [ObservableProperty] private InventoryItem? _equippedChest;
    [ObservableProperty] private InventoryItem? _equippedLegs;
    [ObservableProperty] private InventoryItem? _equippedCape;
    [ObservableProperty] private InventoryItem? _equippedUtility;

    // Filter Options
    public List<string> ItemCategories { get; } = new()
    {
        "All", "Weapon", "Armor", "Tool", "Consumable", "Utility", "Material", "Trophy", "Misc"
    };

    public List<string> SkillCategories { get; } = new()
    {
        "All", "Weapons & Combat", "Survival & Movement"
    };

    public List<string> StatDifficulties { get; } = new()
    {
        "All", "Normal", "Casual", "Hard", "Hardcore", "Immersive", "Very Easy", "Easy", "Hammer", "Custom", "Raw (All)"
    };

    public List<string> StatCategories { get; } = new()
    {
        "All", "Combat", "Mortality", "Exploration & Travel", "Crafting & Building", "Gathering & Agriculture", "General"
    };

    public MainViewModel()
    {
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
            CharacterFiles.Clear();
            foreach (var f in files) CharacterFiles.Add(f);

            if (CharacterFiles.Count > 0)
            {
                // Select the most recently modified non-backup file first, or the first file
                var primary = CharacterFiles.FirstOrDefault(f => !f.Name.Contains("_backup", StringComparison.OrdinalIgnoreCase))
                              ?? CharacterFiles.First();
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

    partial void OnSelectedFileChanged(CharacterFileService.CharacterFileEntry? value)
    {
        if (value != null)
        {
            LoadCharacterFile(value.Path);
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
                    UpdateAllViews();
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

    private void UpdateAllViews()
    {
        if (Profile == null) return;

        // Active Foods
        ActiveFoods.Clear();
        foreach (var food in Profile.ActiveFoods) ActiveFoods.Add(food);

        // Worlds
        Worlds.Clear();
        foreach (var w in Profile.Worlds) Worlds.Add(w);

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

        FilterInventory();
        FilterSkills();
        FilterStats();
        FilterAchievements();
    }

    partial void OnSearchTextChanged(string value)
    {
        FilterInventory();
        FilterSkills();
        FilterStats();
        FilterAchievements();
    }

    partial void OnSelectedItemCategoryChanged(string value) => FilterInventory();
    partial void OnSelectedSkillCategoryChanged(string value) => FilterSkills();
    partial void OnSelectedStatDifficultyChanged(string value) => FilterStats();
    partial void OnSelectedStatCategoryChanged(string value) => FilterStats();

    private void FilterInventory()
    {
        if (Profile == null) return;
        FilteredInventory.Clear();

        string query = SearchText.Trim();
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

        // Sort: Hotbar first, then bag rows, then columns
        foreach (var item in items.OrderBy(i => i.GridY).ThenBy(i => i.GridX))
        {
            FilteredInventory.Add(item);
        }

        if (SelectedItem == null && FilteredInventory.Count > 0)
        {
            SelectedItem = FilteredInventory[0];
        }
    }

    private void FilterSkills()
    {
        if (Profile == null) return;
        FilteredSkills.Clear();

        string query = SearchText.Trim();
        var skills = Profile.Skills.AsEnumerable();

        if (SelectedSkillCategory != "All")
        {
            skills = skills.Where(s => s.Category.Equals(SelectedSkillCategory, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrEmpty(query))
        {
            skills = skills.Where(s => s.SkillName.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var s in skills.OrderByDescending(s => s.Level))
        {
            FilteredSkills.Add(s);
        }
    }

    private void FilterStats()
    {
        if (Profile == null) return;
        FilteredStats.Clear();

        string query = SearchText.Trim();
        var stats = Profile.Stats.AsEnumerable();

        if (SelectedStatDifficulty != "All")
        {
            stats = stats.Where(s => s.DifficultyName.Equals(SelectedStatDifficulty, StringComparison.OrdinalIgnoreCase));
        }

        if (SelectedStatCategory != "All")
        {
            stats = stats.Where(s => s.Category.Equals(SelectedStatCategory, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrEmpty(query))
        {
            stats = stats.Where(s => s.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                     s.Category.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var st in stats.OrderBy(s => s.Category).ThenBy(s => s.Name))
        {
            FilteredStats.Add(st);
        }
    }

    private void FilterAchievements()
    {
        if (Profile == null) return;
        FilteredAchievements.Clear();

        string query = SearchText.Trim();
        var achs = Profile.Achievements.AsEnumerable();

        if (!string.IsNullOrEmpty(query))
        {
            achs = achs.Where(a => a.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                   a.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                   a.Category.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        // Show completed first, then in-progress by progress percent descending
        foreach (var a in achs.OrderByDescending(a => a.IsCompleted).ThenByDescending(a => a.ProgressPercent))
        {
            FilteredAchievements.Add(a);
        }
    }
}
