using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ValheimCharacterApp.Models;

public sealed record BuildIngredientDef(
    string Token,
    string Name,
    int Amount,
    string Biome,
    bool NonTeleportable,
    IReadOnlyList<string> Prefabs);

public sealed partial class BuildPieceItem : ObservableObject
{
    private static readonly IBrush SelectedCardBorder = new ImmutableSolidColorBrush(Color.Parse("#F59E0B"));
    private static readonly IBrush SelectedCardBg = new ImmutableSolidColorBrush(Color.Parse("#1F1C14"));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) BuildingPalette =
        ("🪵", new ImmutableSolidColorBrush(Color.Parse("#1A1814")), new ImmutableSolidColorBrush(Color.Parse("#544329")), new ImmutableSolidColorBrush(Color.Parse("#FBBF24")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) HeavyBuildPalette =
        ("🪨", new ImmutableSolidColorBrush(Color.Parse("#151C26")), new ImmutableSolidColorBrush(Color.Parse("#334A66")), new ImmutableSolidColorBrush(Color.Parse("#93C5FD")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) CraftingPalette =
        ("⚒️", new ImmutableSolidColorBrush(Color.Parse("#1F1714")), new ImmutableSolidColorBrush(Color.Parse("#6B3726")), new ImmutableSolidColorBrush(Color.Parse("#FB923C")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) FurniturePalette =
        ("🪑", new ImmutableSolidColorBrush(Color.Parse("#1B1626")), new ImmutableSolidColorBrush(Color.Parse("#4C3575")), new ImmutableSolidColorBrush(Color.Parse("#C084FC")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) MiscPalette =
        ("🔥", new ImmutableSolidColorBrush(Color.Parse("#131E26")), new ImmutableSolidColorBrush(Color.Parse("#22516B")), new ImmutableSolidColorBrush(Color.Parse("#38BDF8")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) FarmingPalette =
        ("🌱", new ImmutableSolidColorBrush(Color.Parse("#13201B")), new ImmutableSolidColorBrush(Color.Parse("#23543E")), new ImmutableSolidColorBrush(Color.Parse("#4ADE80")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) FeastsPalette =
        ("🍽️", new ImmutableSolidColorBrush(Color.Parse("#22151B")), new ImmutableSolidColorBrush(Color.Parse("#632940")), new ImmutableSolidColorBrush(Color.Parse("#FB7185")));

    public static (string Rune, IBrush Background, IBrush Border, IBrush Accent) GetCategoryPalette(string category) =>
        category switch
        {
            "Building" => BuildingPalette,
            "Heavy Build" => HeavyBuildPalette,
            "Crafting" => CraftingPalette,
            "Furniture" => FurniturePalette,
            "Misc" => MiscPalette,
            "Farming & Terrain" => FarmingPalette,
            "Feasts & Platters" => FeastsPalette,
            _ => BuildingPalette
        };

    public string Id { get; }
    public string Token { get; }
    public string Name { get; }
    public string Tool { get; }
    public string Category { get; }
    public string Station { get; }
    public string StationDisplay { get; }
    public bool HasStation { get; }
    public string Biome { get; }
    public bool IsSeasonal { get; }
    public bool ShowToolBadge { get; }
    public bool HasNonTeleportableIngredient { get; }
    public IReadOnlyList<BuildIngredientDef> Resources { get; }

    public string CategoryRune { get; }
    public Bitmap? IconBitmap => Services.GameIconService.GetPieceIcon(Id, Token, Name);
    public bool HasIcon => IconBitmap != null;
    public IBrush BaseTileBackground { get; }
    public IBrush BaseTileBorderBrush { get; }
    public IBrush CategoryAccentColor { get; }

    public string RecipeSummary { get; }
    public string FullTooltip { get; }

    private readonly string _searchIndex;
    private readonly Action<BuildPieceItem, int>? _onAddRequested;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSelectedInList))]
    [NotifyPropertyChangedFor(nameof(SelectedBadgeText))]
    [NotifyPropertyChangedFor(nameof(TileBackground))]
    [NotifyPropertyChangedFor(nameof(TileBorderBrush))]
    private int _selectedQuantity;

    public bool IsSelectedInList => SelectedQuantity > 0;
    public string SelectedBadgeText => $"×{SelectedQuantity:N0} in list";
    public IBrush TileBackground => SelectedQuantity > 0 ? SelectedCardBg : BaseTileBackground;
    public IBrush TileBorderBrush => SelectedQuantity > 0 ? SelectedCardBorder : BaseTileBorderBrush;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UnlockBadgeText))]
    [NotifyPropertyChangedFor(nameof(UnlockBadgeBackground))]
    [NotifyPropertyChangedFor(nameof(UnlockBadgeBorder))]
    [NotifyPropertyChangedFor(nameof(UnlockBadgeForeground))]
    [NotifyPropertyChangedFor(nameof(ShowNotBuiltBadge))]
    [NotifyPropertyChangedFor(nameof(CardOpacity))]
    private bool _hasCharacterStatus;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UnlockBadgeText))]
    [NotifyPropertyChangedFor(nameof(UnlockBadgeBackground))]
    [NotifyPropertyChangedFor(nameof(UnlockBadgeBorder))]
    [NotifyPropertyChangedFor(nameof(UnlockBadgeForeground))]
    [NotifyPropertyChangedFor(nameof(ShowNotBuiltBadge))]
    [NotifyPropertyChangedFor(nameof(CardOpacity))]
    private bool _isUnlocked;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBeenBuilt))]
    [NotifyPropertyChangedFor(nameof(BuiltBadgeText))]
    [NotifyPropertyChangedFor(nameof(ShowNotBuiltBadge))]
    private int _builtCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowNotBuiltBadge))]
    private bool _hasBuiltCountTracking;

    public bool HasBeenBuilt => BuiltCount > 0;
    public bool ShowNotBuiltBadge => HasCharacterStatus && HasBuiltCountTracking && IsUnlocked && BuiltCount == 0;
    public string BuiltBadgeText => $"🔨 Built ×{BuiltCount:N0}";
    public string UnlockBadgeText => IsUnlocked ? "✓ Unlocked" : "🔒 Locked";
    public string UnlockBadgeBackground => IsUnlocked ? "#143825" : "#2D181B";
    public string UnlockBadgeBorder => IsUnlocked ? "#22C55E" : "#991B1B";
    public string UnlockBadgeForeground => IsUnlocked ? "#4ADE80" : "#F87171";
    public double CardOpacity => (!HasCharacterStatus || IsUnlocked || IsSelectedInList) ? 1.0 : 0.72;

    public BuildPieceItem(
        string id,
        string token,
        string name,
        string tool,
        string category,
        string station,
        string biome,
        bool isSeasonal,
        IReadOnlyList<BuildIngredientDef> resources,
        Action<BuildPieceItem, int>? onAddRequested = null)
    {
        Id = id;
        Token = token;
        Name = name;
        Tool = tool;
        Category = category;
        Station = station;
        StationDisplay = string.IsNullOrEmpty(station) ? "No Station" : station;
        HasStation = !string.IsNullOrEmpty(station);
        Biome = biome;
        IsSeasonal = isSeasonal;
        ShowToolBadge = !tool.Equals("Hammer", StringComparison.OrdinalIgnoreCase);
        Resources = resources;
        HasNonTeleportableIngredient = resources.Any(r => r.NonTeleportable);
        _onAddRequested = onAddRequested;

        var palette = GetCategoryPalette(category);
        CategoryRune = palette.Rune;
        BaseTileBackground = palette.Background;
        BaseTileBorderBrush = palette.Border;
        CategoryAccentColor = palette.Accent;

        RecipeSummary = string.Join(", ", resources.Select(r => $"{r.Name} ×{r.Amount}"));

        var tip = new StringBuilder();
        tip.AppendLine($"{Name} ({Id})");
        tip.AppendLine($"Category: {Category}  •  Tool: {Tool}");
        tip.AppendLine($"Station: {StationDisplay}  •  Biome: {(string.IsNullOrEmpty(Biome) ? "Any" : Biome)}");
        if (IsSeasonal)
        {
            tip.AppendLine("Seasonal piece (Yule / Midsummer / Halloween)");
        }
        tip.AppendLine();
        tip.AppendLine("Resources per piece:");
        foreach (var r in resources)
        {
            string portalNote = r.NonTeleportable ? "  [🚫 No Portal]" : "";
            tip.AppendLine($"  • {r.Name} ×{r.Amount}{portalNote}");
        }
        FullTooltip = tip.ToString().TrimEnd();

        var searchSb = new StringBuilder(128);
        searchSb.Append(NormalizeSearch(Name)).Append(' ')
                .Append(NormalizeSearch(Id)).Append(' ')
                .Append(NormalizeSearch(Token)).Append(' ')
                .Append(NormalizeSearch(Category)).Append(' ')
                .Append(NormalizeSearch(Tool)).Append(' ')
                .Append(NormalizeSearch(StationDisplay)).Append(' ')
                .Append(NormalizeSearch(Biome));
        if (IsSeasonal)
        {
            searchSb.Append(" seasonal yule maypole halloween");
        }
        foreach (var r in resources)
        {
            searchSb.Append(' ').Append(NormalizeSearch(r.Name));
            if (r.NonTeleportable)
            {
                searchSb.Append(" noportal metal ore");
            }
        }
        _searchIndex = searchSb.ToString();
    }

    [RelayCommand]
    private void AddOne() => _onAddRequested?.Invoke(this, 1);

    [RelayCommand]
    private void AddFive() => _onAddRequested?.Invoke(this, 5);

    [RelayCommand]
    private void AddTen() => _onAddRequested?.Invoke(this, 10);

    public bool MatchesQuery(string normalizedQuery, string[]? normalizedTokens)
    {
        if (normalizedTokens is { Length: > 1 })
        {
            for (int i = 0; i < normalizedTokens.Length; i++)
            {
                if (!_searchIndex.Contains(normalizedTokens[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }
            return true;
        }

        return _searchIndex.Contains(normalizedQuery, StringComparison.Ordinal);
    }

    public static string NormalizeSearch(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        string formD = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (char c in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}

public sealed partial class SelectedBuildPieceEntry : ObservableObject
{
    public BuildPieceItem Piece { get; }
    private readonly Action? _onChanged;
    private readonly Action<SelectedBuildPieceEntry>? _onRemoveRequested;
    private readonly Action<string>? _onAddStationRequested;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QuantityText))]
    [NotifyPropertyChangedFor(nameof(SubtotalSummary))]
    private int _quantity;

    [ObservableProperty]
    private bool _needsStationPiece;

    [ObservableProperty]
    private string _missingStationName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUpgradeGroup))]
    private StationUpgradeGroup? _upgradeGroup;

    public bool HasUpgradeGroup => UpgradeGroup != null;

    public SelectedBuildPieceEntry(
        BuildPieceItem piece,
        int initialQuantity,
        Action? onChanged,
        Action<SelectedBuildPieceEntry>? onRemoveRequested,
        Action<string>? onAddStationRequested = null)
    {
        Piece = piece;
        _onChanged = onChanged;
        _onRemoveRequested = onRemoveRequested;
        _onAddStationRequested = onAddStationRequested;
        _quantity = Math.Clamp(initialQuantity, 1, 99999);
        Piece.SelectedQuantity = _quantity;
    }

    public string QuantityText
    {
        get => Quantity.ToString(CultureInfo.InvariantCulture);
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            if (int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                if (parsed <= 0)
                {
                    _onRemoveRequested?.Invoke(this);
                    return;
                }

                int clamped = Math.Clamp(parsed, 1, 99999);
                if (clamped != Quantity)
                {
                    Quantity = clamped;
                }
            }
        }
    }

    public string SubtotalSummary =>
        string.Join(", ", Piece.Resources.Select(r => $"{r.Name} ×{(long)r.Amount * Quantity:N0}"));

    partial void OnQuantityChanged(int value)
    {
        Piece.SelectedQuantity = value;
        _onChanged?.Invoke();
    }

    [RelayCommand]
    private void Increment()
    {
        Quantity = Math.Min(99999, Quantity + 1);
    }

    [RelayCommand]
    private void IncrementTen()
    {
        Quantity = Math.Min(99999, Quantity + 10);
    }

    [RelayCommand]
    private void Decrement()
    {
        if (Quantity <= 1)
        {
            _onRemoveRequested?.Invoke(this);
        }
        else
        {
            Quantity--;
        }
    }

    [RelayCommand]
    private void DecrementTen()
    {
        if (Quantity <= 1)
        {
            _onRemoveRequested?.Invoke(this);
        }
        else
        {
            Quantity = Math.Max(1, Quantity - 10);
        }
    }

    [RelayCommand]
    private void Remove()
    {
        _onRemoveRequested?.Invoke(this);
    }

    [RelayCommand]
    private void AddRequiredStation()
    {
        if (!string.IsNullOrEmpty(MissingStationName))
        {
            _onAddStationRequested?.Invoke(MissingStationName);
        }
    }
}

public sealed class BuildResourceTotalItem
{
    private static readonly IBrush ReadyRowBg = new ImmutableSolidColorBrush(Color.Parse("#13221B"));
    private static readonly IBrush ReadyRowBorder = new ImmutableSolidColorBrush(Color.Parse("#22543D"));
    private static readonly IBrush DefaultRowBg = new ImmutableSolidColorBrush(Color.Parse("#161F2C"));
    private static readonly IBrush DefaultRowBorder = new ImmutableSolidColorBrush(Color.Parse("#2A3649"));

    private static readonly IBrush ReadyBadgeBg = new ImmutableSolidColorBrush(Color.Parse("#143326"));
    private static readonly IBrush ReadyBadgeBorder = new ImmutableSolidColorBrush(Color.Parse("#10B981"));
    private static readonly IBrush ReadyBadgeFg = new ImmutableSolidColorBrush(Color.Parse("#34D399"));

    private static readonly IBrush PartialBadgeBg = new ImmutableSolidColorBrush(Color.Parse("#2D2212"));
    private static readonly IBrush PartialBadgeBorder = new ImmutableSolidColorBrush(Color.Parse("#D97706"));
    private static readonly IBrush PartialBadgeFg = new ImmutableSolidColorBrush(Color.Parse("#FBBF24"));

    private static readonly IBrush MissingBadgeBg = new ImmutableSolidColorBrush(Color.Parse("#2B161E"));
    private static readonly IBrush MissingBadgeBorder = new ImmutableSolidColorBrush(Color.Parse("#9F1239"));
    private static readonly IBrush MissingBadgeFg = new ImmutableSolidColorBrush(Color.Parse("#FDA4AF"));

    public string Token { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public Bitmap? IconBitmap => Services.GameIconService.GetItemIcon(null, Name, Token);
    public bool HasIcon => IconBitmap != null;
    public string Biome { get; init; } = string.Empty;
    public bool HasBiome => !string.IsNullOrEmpty(Biome);
    public bool NonTeleportable { get; init; }
    public long TotalAmount { get; init; }
    public string TotalAmountDisplay => $"×{TotalAmount:N0}";

    public bool HasProfileLoaded { get; init; }
    public long InBagAmount { get; init; }
    public long MissingAmount => Math.Max(0, TotalAmount - InBagAmount);
    public bool IsSatisfiedInBag => HasProfileLoaded && InBagAmount >= TotalAmount;

    public string ContributorsSummary { get; init; } = string.Empty;
    public string ContributorsTooltip { get; init; } = string.Empty;

    public IBrush RowBackground => IsSatisfiedInBag ? ReadyRowBg : DefaultRowBg;
    public IBrush RowBorderBrush => IsSatisfiedInBag ? ReadyRowBorder : DefaultRowBorder;

    public string BagStatusText
    {
        get
        {
            if (!HasProfileLoaded) return string.Empty;
            if (IsSatisfiedInBag) return $"✓ In Bag ({InBagAmount:N0})";
            if (InBagAmount > 0) return $"Bag: {InBagAmount:N0} • Missing {MissingAmount:N0}";
            return $"Missing {MissingAmount:N0} (0 in bag)";
        }
    }

    public IBrush BagStatusBackground =>
        IsSatisfiedInBag ? ReadyBadgeBg : (InBagAmount > 0 ? PartialBadgeBg : MissingBadgeBg);

    public IBrush BagStatusBorderBrush =>
        IsSatisfiedInBag ? ReadyBadgeBorder : (InBagAmount > 0 ? PartialBadgeBorder : MissingBadgeBorder);

    public IBrush BagStatusForeground =>
        IsSatisfiedInBag ? ReadyBadgeFg : (InBagAmount > 0 ? PartialBadgeFg : MissingBadgeFg);
}

public static class BuildStationRegistry
{
    public static readonly IReadOnlyDictionary<string, string> StationNameToPieceId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Workbench"] = "piece_workbench",
        ["Stonecutter"] = "piece_stonecutter",
        ["Forge"] = "forge",
        ["Black Forge"] = "blackforge",
        ["Artisan Table"] = "piece_artisanstation",
        ["Galdr Table"] = "piece_magetable"
    };

    public static readonly IReadOnlyDictionary<string, string[]> StationPieceIdToUpgradePieceIds = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["piece_workbench"] = new[] { "piece_workbench_ext1", "piece_workbench_ext2", "piece_workbench_ext3", "piece_workbench_ext4" },
        ["forge"] = new[] { "forge_ext2", "forge_ext5", "forge_ext1", "forge_ext6", "forge_ext3", "forge_ext4" },
        ["piece_cauldron"] = new[] { "cauldron_ext1_spice", "cauldron_ext3_butchertable", "cauldron_ext4_pots", "cauldron_ext5_mortarandpestle", "cauldron_ext6_rollingpins", "cauldron_ext7_smoker" },
        ["blackforge"] = new[] { "blackforge_ext1", "blackforge_ext2_vise", "blackforge_ext3_metalcutter", "blackforge_ext4_gemcutter", "blackforge_ext5_apron" },
        ["piece_magetable"] = new[] { "piece_magetable_ext", "piece_magetable_ext2", "piece_magetable_ext3", "piece_magetable_ext4" },
        ["piece_artisanstation"] = new[] { "artisan_ext1" }
    };
}

public sealed partial class MissingStationItem : ObservableObject
{
    public string StationName { get; init; } = string.Empty;
    public BuildPieceItem StationPiece { get; init; } = null!;
    public int RequiredByPiecesCount { get; init; }
    public Action<BuildPieceItem>? OnAddRequested { get; init; }

    public string ButtonText => $"+1 {StationPiece.Name}";
    public string ToolTipText => $"Add 1x {StationPiece.Name} ({StationPiece.RecipeSummary}) — required by {RequiredByPiecesCount} selected piece(s)";

    [RelayCommand]
    private void Add()
    {
        OnAddRequested?.Invoke(StationPiece);
    }
}

public sealed partial class StationUpgradeOption : ObservableObject
{
    public BuildPieceItem UpgradePiece { get; }
    public string StationName { get; }
    private readonly Action<BuildPieceItem> _onAddRequested;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    [NotifyPropertyChangedFor(nameof(ToolTipText))]
    private bool _isInSelectedList;

    public StationUpgradeOption(BuildPieceItem upgradePiece, string stationName, bool isInList, Action<BuildPieceItem> onAddRequested)
    {
        UpgradePiece = upgradePiece;
        StationName = stationName;
        _isInSelectedList = isInList;
        _onAddRequested = onAddRequested;
    }

    public string ButtonText => IsInSelectedList ? $"✓ {UpgradePiece.Name}" : $"+ {UpgradePiece.Name}";
    public string ToolTipText => IsInSelectedList
        ? $"{UpgradePiece.Name} is in build list ({UpgradePiece.RecipeSummary})"
        : $"Add {UpgradePiece.Name} ({UpgradePiece.RecipeSummary}) to build list";

    [RelayCommand]
    private void Add()
    {
        _onAddRequested(UpgradePiece);
    }
}

public sealed partial class StationUpgradeGroup : ObservableObject
{
    public BuildPieceItem StationPiece { get; }
    public string StationName => StationPiece.Name;
    public IReadOnlyList<StationUpgradeOption> Upgrades { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    [NotifyPropertyChangedFor(nameof(HasMissingUpgrades))]
    private int _includedUpgradesCount;

    public int TotalUpgradesCount => Upgrades.Count;
    public bool HasMissingUpgrades => IncludedUpgradesCount < TotalUpgradesCount;
    public string StatusSummary => $"{IncludedUpgradesCount} of {TotalUpgradesCount} upgrades included";

    private readonly Action<StationUpgradeGroup> _onAddAllRequested;

    public StationUpgradeGroup(BuildPieceItem stationPiece, IReadOnlyList<StationUpgradeOption> upgrades, Action<StationUpgradeGroup> onAddAllRequested)
    {
        StationPiece = stationPiece;
        Upgrades = upgrades;
        _onAddAllRequested = onAddAllRequested;
        _includedUpgradesCount = upgrades.Count(u => u.IsInSelectedList);
    }

    public void RefreshCounts()
    {
        IncludedUpgradesCount = Upgrades.Count(u => u.IsInSelectedList);
    }

    [RelayCommand]
    private void AddAllMissing()
    {
        _onAddAllRequested(this);
    }
}


public sealed class SavedBuildPieceRecord
{
    public string PieceId { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
}

public sealed partial class SavedBuildPlan : ObservableObject
{
    [ObservableProperty]
    private string _id = Guid.NewGuid().ToString("N");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DisplayTitle))]
    [NotifyPropertyChangedFor(nameof(FullSummary))]
    private string _name = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullSummary))]
    private DateTime _createdAt = DateTime.Now;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FullSummary))]
    private DateTime _lastModified = DateTime.Now;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPieces))]
    [NotifyPropertyChangedFor(nameof(TotalPieceTypes))]
    [NotifyPropertyChangedFor(nameof(DisplayTitle))]
    [NotifyPropertyChangedFor(nameof(FullSummary))]
    private List<SavedBuildPieceRecord> _items = new();

    public int TotalPieces => Items?.Sum(i => i.Quantity) ?? 0;
    public int TotalPieceTypes => Items?.Count ?? 0;
    public string DisplayTitle => $"{Name} ({TotalPieces:N0} pcs, {TotalPieceTypes} types)";
    public string FullSummary => $"{Name}\n{TotalPieces:N0} pieces across {TotalPieceTypes} types\nSaved: {LastModified:yyyy-MM-dd HH:mm}";

    public void NotifyItemsChanged()
    {
        OnPropertyChanged(nameof(TotalPieces));
        OnPropertyChanged(nameof(TotalPieceTypes));
        OnPropertyChanged(nameof(DisplayTitle));
        OnPropertyChanged(nameof(FullSummary));
    }
}

