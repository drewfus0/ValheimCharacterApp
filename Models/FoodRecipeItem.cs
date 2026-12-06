using System;
using System.Collections.Generic;
using System.Text;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ValheimCharacterApp.Models;

public sealed record FoodIngredientEntry(string Quantity, string Name)
{
    public bool HasQuantity => !string.IsNullOrEmpty(Quantity);
    public Bitmap? IconBitmap => Services.FoodIconService.GetIngredientIcon(Name);
    public bool HasIcon => IconBitmap != null;
}

public sealed partial class FoodRecipeItem : ObservableObject
{
    private static readonly IBrush MealSelectedBg = new ImmutableSolidColorBrush(Color.Parse("#1F1C14"));
    private static readonly IBrush MealSelectedBorder = new ImmutableSolidColorBrush(Color.Parse("#F59E0B"));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) HealthPalette =
        ("❤️", new ImmutableSolidColorBrush(Color.Parse("#1E1418")), new ImmutableSolidColorBrush(Color.Parse("#5E2630")), new ImmutableSolidColorBrush(Color.Parse("#FB7185")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) StaminaPalette =
        ("⚡", new ImmutableSolidColorBrush(Color.Parse("#1D1A12")), new ImmutableSolidColorBrush(Color.Parse("#5B4A1E")), new ImmutableSolidColorBrush(Color.Parse("#FBBF24")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) EitrPalette =
        ("✨", new ImmutableSolidColorBrush(Color.Parse("#1A1424")), new ImmutableSolidColorBrush(Color.Parse("#4C2B73")), new ImmutableSolidColorBrush(Color.Parse("#C084FC")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) BalancedPalette =
        ("⚖️", new ImmutableSolidColorBrush(Color.Parse("#121D24")), new ImmutableSolidColorBrush(Color.Parse("#245269")), new ImmutableSolidColorBrush(Color.Parse("#38BDF8")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) FeastPalette =
        ("🍽️", new ImmutableSolidColorBrush(Color.Parse("#142019")), new ImmutableSolidColorBrush(Color.Parse("#23573E")), new ImmutableSolidColorBrush(Color.Parse("#34D399")));

    private static readonly (string Rune, IBrush Bg, IBrush Border, IBrush Accent) PotionPalette =
        ("🧪", new ImmutableSolidColorBrush(Color.Parse("#111F24")), new ImmutableSolidColorBrush(Color.Parse("#1F5B6B")), new ImmutableSolidColorBrush(Color.Parse("#2DD4BF")));

    public static (string Rune, IBrush Background, IBrush Border, IBrush Accent) GetFocusPalette(string focus) =>
        focus switch
        {
            "Health" => HealthPalette,
            "Stamina" => StaminaPalette,
            "Eitr" => EitrPalette,
            "Balanced" => BalancedPalette,
            "Feast" => FeastPalette,
            "Potion" => PotionPalette,
            _ => HealthPalette
        };

    public string Token { get; }
    public IReadOnlyList<string> RecipeTokens { get; }
    public string Name { get; }
    public string Biome { get; }
    public string Station { get; }
    public int StationLevel { get; }
    public string StationDisplay => StationLevel > 1 ? $"{Station} Lv.{StationLevel}" : Station;
    public int Health { get; }
    public int Stamina { get; }
    public int Eitr { get; }
    public int TotalStats => Health + Stamina + Eitr;
    public int DurationMin { get; }
    public int Regen { get; }
    public string Focus { get; }
    public string Effect { get; }
    public bool IsPotion => Focus.Equals("Potion", StringComparison.OrdinalIgnoreCase);
    public bool IsFood => !IsPotion;
    public bool HasEffect => !string.IsNullOrEmpty(Effect);
    public bool ShowDuration => DurationMin > 0;
    public string Ingredients { get; }
    public IReadOnlyList<FoodIngredientEntry> IngredientList { get; }

    public Bitmap? IconBitmap => Services.FoodIconService.GetIcon(Token) ?? Services.GameIconService.GetItemIcon(null, Name, Token);
    public bool HasIcon => IconBitmap != null;
    public double IconOpacity => (IsCraftable || IsInMealPlan || HasInBag) ? 1.0 : 0.65;

    public string FocusRune { get; }
    public IBrush BaseBackground { get; }
    public IBrush BaseBorderBrush { get; }
    public IBrush FocusAccentColor { get; }

    public bool HasEitr => Eitr > 0;
    public string HealthText => $"❤️ {Health}";
    public string StaminaText => $"⚡ {Stamina}";
    public string EitrText => $"✨ {Eitr}";
    public string DurationText => $"⏱ {DurationMin}m";
    public string RegenText => $"+{Regen} hp/t";

    private readonly string _searchIndex;
    private readonly Action<FoodRecipeItem>? _onToggleMealPlan;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CraftableBadgeText))]
    [NotifyPropertyChangedFor(nameof(CraftableBadgeBg))]
    [NotifyPropertyChangedFor(nameof(CraftableBadgeBorder))]
    [NotifyPropertyChangedFor(nameof(CraftableBadgeFg))]
    [NotifyPropertyChangedFor(nameof(CardOpacity))]
    private bool _isCraftable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInBag))]
    [NotifyPropertyChangedFor(nameof(InBagBadgeText))]
    private int _inBagCount;

    [ObservableProperty]
    private bool _isCurrentlyActive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCraftedOrEaten))]
    [NotifyPropertyChangedFor(nameof(HistoryDisplay))]
    private int _timesCrafted;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCraftedOrEaten))]
    [NotifyPropertyChangedFor(nameof(HistoryDisplay))]
    private int _timesEaten;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TileBackground))]
    [NotifyPropertyChangedFor(nameof(TileBorderBrush))]
    [NotifyPropertyChangedFor(nameof(MealButtonText))]
    private bool _isInMealPlan;

    public bool HasInBag => InBagCount > 0;
    public string InBagBadgeText => $"🎒 ×{InBagCount:N0}";
    public bool HasCraftedOrEaten => TimesCrafted > 0 || TimesEaten > 0;
    public string HistoryDisplay => (TimesCrafted, TimesEaten) switch
    {
        (> 0, > 0) => $"Cooked {TimesCrafted:N0} • Eaten {TimesEaten:N0}",
        (> 0, 0) => $"Cooked {TimesCrafted:N0}",
        (0, > 0) => $"Eaten {TimesEaten:N0}",
        _ => string.Empty
    };

    public string CraftableBadgeText => IsCraftable ? "✓ Craftable" : "🔒 Locked";
    public string CraftableBadgeBg => IsCraftable ? "#143825" : "#2D181B";
    public string CraftableBadgeBorder => IsCraftable ? "#22C55E" : "#991B1B";
    public string CraftableBadgeFg => IsCraftable ? "#4ADE80" : "#F87171";
    public double CardOpacity => (IsCraftable || IsInMealPlan || HasInBag) ? 1.0 : 0.68;

    public IBrush TileBackground => IsInMealPlan ? MealSelectedBg : BaseBackground;
    public IBrush TileBorderBrush => IsInMealPlan ? MealSelectedBorder : BaseBorderBrush;
    public string MealButtonText => IsInMealPlan ? "✓ In Meal" : "+ Meal";

    public FoodRecipeItem(
        string token,
        IReadOnlyList<string> recipeTokens,
        string name,
        string biome,
        string station,
        int stationLevel,
        int health,
        int stamina,
        int eitr,
        int durationMin,
        int regen,
        string focus,
        string ingredients,
        string effect = "",
        Action<FoodRecipeItem>? onToggleMealPlan = null)
    {
        Token = token;
        RecipeTokens = recipeTokens;
        Name = name;
        Biome = biome;
        Station = station;
        StationLevel = stationLevel;
        Health = health;
        Stamina = stamina;
        Eitr = eitr;
        DurationMin = durationMin;
        Regen = regen;
        Focus = focus;
        Effect = effect;
        Ingredients = ingredients;
        IngredientList = ParseIngredients(ingredients);
        _onToggleMealPlan = onToggleMealPlan;

        var palette = GetFocusPalette(focus);
        FocusRune = palette.Rune;
        BaseBackground = palette.Background;
        BaseBorderBrush = palette.Border;
        FocusAccentColor = palette.Accent;

        var sb = new StringBuilder(160);
        sb.Append(BuildPieceItem.NormalizeSearch(name)).Append(' ')
          .Append(BuildPieceItem.NormalizeSearch(biome)).Append(' ')
          .Append(BuildPieceItem.NormalizeSearch(station)).Append(' ')
          .Append(BuildPieceItem.NormalizeSearch(focus)).Append(' ')
          .Append(BuildPieceItem.NormalizeSearch(effect)).Append(' ')
          .Append(BuildPieceItem.NormalizeSearch(ingredients));
        if (IsPotion) sb.Append(" mead potion brew tonic");
        _searchIndex = sb.ToString();
    }

    [RelayCommand]
    private void ToggleMealPlan() => _onToggleMealPlan?.Invoke(this);

    public bool MatchesQuery(string normalizedQuery)
    {
        if (string.IsNullOrEmpty(normalizedQuery)) return true;
        return _searchIndex.Contains(normalizedQuery, StringComparison.Ordinal);
    }

    private static IReadOnlyList<FoodIngredientEntry> ParseIngredients(string raw)
    {
        var list = new List<FoodIngredientEntry>();
        if (string.IsNullOrWhiteSpace(raw)) return list;

        foreach (var segment in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int spaceIdx = segment.IndexOf(' ');
            if (spaceIdx > 0 && int.TryParse(segment.AsSpan(0, spaceIdx), out int qty))
            {
                string itemName = segment.Substring(spaceIdx + 1).Trim();
                list.Add(new FoodIngredientEntry($"{qty}×", itemName));
            }
            else
            {
                list.Add(new FoodIngredientEntry(string.Empty, segment));
            }
        }
        return list;
    }
}
