using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Avalonia.Platform;

namespace ValheimCharacterApp.Services;

public sealed class ValheimGameData
{
    private static readonly Lazy<ValheimGameData> _instance = new(() => new ValheimGameData());
    public static ValheimGameData Instance => _instance.Value;

    public record DropEntryDef(string ItemPrefab, float BaseChance, bool ScalesWithStars);
    public record CreatureDropsDef(string Prefab, string DisplayName, int MaxStars, string Biome, List<DropEntryDef> Drops);
    public record TokenEntry(string Token, string Name, string Biome);
    public record StatIndexEntry(string Key, int StatIndex, string Name, string Biome);
    public record BuildPieceResourceRaw(string Token, string Name, int Amount, string Biome, bool NonTeleportable, List<string> Prefabs);
    public record BuildPieceRaw(string Id, string Token, string Name, string Tool, string Category, string Station, string Biome, bool IsSeasonal, List<BuildPieceResourceRaw> Resources);
    public record FoodRecipeRaw(string Token, List<string> RecipeTokens, string Name, string Biome, string Station, int StationLevel, int Health, int Stamina, int Eitr, int DurationMin, int Regen, string Focus, string Ingredients, string Effect);
    public record ForgeIdolDef(string IdolPrefab, string IdolName, int Amount);

    public IReadOnlyList<string> BiomeOrder => _biomeOrder;
    public IReadOnlyDictionary<string, string> DropItemNames => _dropItemNames;
    public IReadOnlyList<CreatureDropsDef> CreatureDrops => _creatureDrops;
    public IReadOnlyDictionary<string, CreatureDropsDef> CreatureDropsByPrefab => _creatureDropsByPrefab;
    public IReadOnlyList<BuildPieceRaw> BuildPieces => _buildPieces;
    public IReadOnlyList<FoodRecipeRaw> FoodRecipes => _foodRecipes;
    public IReadOnlyDictionary<string, ForgeIdolDef> ForgeIdolsByPrefab => _forgeIdolsByPrefab;

    public IReadOnlyList<TokenEntry> Craftable => _craftable;
    public IReadOnlyList<TokenEntry> CraftableWeapons => _craftableWeapons;
    public IReadOnlyList<TokenEntry> CookedFood => _cookedFood;
    public IReadOnlyList<TokenEntry> FoodEaten => _foodEaten;
    public IReadOnlyList<TokenEntry> Buildable => _buildable;
    public IReadOnlyList<TokenEntry> Enemies => _enemies;
    public IReadOnlyList<TokenEntry> AllCreatures => _allCreatures;
    public IReadOnlyList<TokenEntry> Bosses => _bosses;
    public IReadOnlyList<TokenEntry> Minibosses => _minibosses;
    public IReadOnlyList<TokenEntry> Fish => _fish;
    public IReadOnlyList<TokenEntry> Trophies => _trophies;
    public IReadOnlyList<StatIndexEntry> DeathKinds => _deathKinds;
    public IReadOnlyList<StatIndexEntry> TreeVarieties => _treeVarieties;
    public IReadOnlyDictionary<string, string> UpgradableItems => _upgradableItems;

    private readonly List<string> _biomeOrder = new();
    private readonly Dictionary<string, string> _dropItemNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<CreatureDropsDef> _creatureDrops = new();
    private readonly Dictionary<string, CreatureDropsDef> _creatureDropsByPrefab = new(StringComparer.OrdinalIgnoreCase);

    private readonly List<TokenEntry> _craftable = new();
    private readonly List<TokenEntry> _craftableWeapons = new();
    private readonly List<TokenEntry> _cookedFood = new();
    private readonly List<TokenEntry> _foodEaten = new();
    private readonly List<TokenEntry> _buildable = new();
    private readonly List<TokenEntry> _enemies = new();
    private readonly List<TokenEntry> _allCreatures = new();
    private readonly List<TokenEntry> _bosses = new();
    private readonly List<TokenEntry> _minibosses = new();
    private readonly List<TokenEntry> _fish = new();
    private readonly List<TokenEntry> _trophies = new();
    private readonly List<StatIndexEntry> _deathKinds = new();
    private readonly List<StatIndexEntry> _treeVarieties = new();
    private readonly Dictionary<string, string> _upgradableItems = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<BuildPieceRaw> _buildPieces = new();
    private readonly List<FoodRecipeRaw> _foodRecipes = new();
    private readonly Dictionary<string, ForgeIdolDef> _forgeIdolsByPrefab = new(StringComparer.OrdinalIgnoreCase);

    private ValheimGameData()
    {
        LoadDropCounters();
        LoadAchievementLists();
        LoadBuildPieces();
        LoadFoodRecipes();
        LoadForgeIdols();
    }

    public int GetBiomeRank(string biome)
    {
        if (string.IsNullOrEmpty(biome)) return 99;
        for (int i = 0; i < _biomeOrder.Count; i++)
        {
            if (_biomeOrder[i].Equals(biome, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return 99;
    }

    private static Stream? OpenAssetStream(string fileName)
    {
        try
        {
            var uri = new Uri($"avares://ValheimCharacterApp/Assets/{fileName}");
            if (AssetLoader.Exists(uri))
            {
                return AssetLoader.Open(uri);
            }
        }
        catch
        {
            // Headless / test fallback
        }

        string[] candidates =
        {
            Path.Combine(AppContext.BaseDirectory, "Assets", fileName),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Assets", fileName),
            Path.Combine(@"c:\Users\drewf\vscode\ValheimCharacterApp\Assets", fileName)
        };

        foreach (var path in candidates)
        {
            if (File.Exists(path))
            {
                return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            }
        }

        return null;
    }

    private void LoadDropCounters()
    {
        try
        {
            using var stream = OpenAssetStream("drop_counters.json");
            if (stream == null) return;

            using var doc = JsonDocument.Parse(stream);
            var root = doc.RootElement;

            if (root.TryGetProperty("biomes", out var biomesEl))
            {
                foreach (var b in biomesEl.EnumerateArray())
                {
                    string s = b.GetString() ?? "";
                    if (!string.IsNullOrEmpty(s)) _biomeOrder.Add(s);
                }
            }

            if (root.TryGetProperty("itemNames", out var itemsEl))
            {
                foreach (var prop in itemsEl.EnumerateObject())
                {
                    _dropItemNames[prop.Name] = prop.Value.GetString() ?? prop.Name;
                }
            }

            if (root.TryGetProperty("creatures", out var creaturesEl))
            {
                foreach (var prop in creaturesEl.EnumerateObject())
                {
                    string prefab = prop.Name;
                    var obj = prop.Value;
                    string name = obj.GetProperty("name").GetString() ?? prefab;
                    int maxStars = obj.GetProperty("maxStars").GetInt32();
                    string biome = obj.TryGetProperty("biome", out var bEl) ? (bEl.GetString() ?? "") : "";

                    var drops = new List<DropEntryDef>();
                    if (obj.TryGetProperty("drops", out var dropsEl))
                    {
                        foreach (var d in dropsEl.EnumerateArray())
                        {
                            string item = d.GetProperty("item").GetString() ?? "";
                            float chance = (float)d.GetProperty("chance").GetDouble();
                            bool scales = d.GetProperty("scales").GetBoolean();
                            drops.Add(new DropEntryDef(item, chance, scales));
                        }
                    }

                    var def = new CreatureDropsDef(prefab, name, maxStars, biome, drops);
                    _creatureDrops.Add(def);
                    _creatureDropsByPrefab[prefab] = def;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading drop_counters.json: {ex.Message}");
        }
    }

    private void LoadAchievementLists()
    {
        try
        {
            using var stream = OpenAssetStream("achievement_lists.json");
            if (stream == null) return;

            using var doc = JsonDocument.Parse(stream);
            var root = doc.RootElement;

            ReadTokenList(root, "craftable", _craftable);
            ReadTokenList(root, "craftableWeapons", _craftableWeapons);
            ReadTokenList(root, "cookedFood", _cookedFood);
            ReadTokenList(root, "foodEaten", _foodEaten);
            ReadTokenList(root, "buildable", _buildable);
            ReadTokenList(root, "enemies", _enemies);
            ReadTokenList(root, "allCreatures", _allCreatures);
            ReadTokenList(root, "bosses", _bosses);
            ReadTokenList(root, "minibosses", _minibosses);
            ReadTokenList(root, "fish", _fish);
            ReadTokenList(root, "trophies", _trophies);

            ReadStatIndexList(root, "deathKinds", _deathKinds);
            ReadStatIndexList(root, "treeVarieties", _treeVarieties);

            if (root.TryGetProperty("upgradableItems", out var upgEl))
            {
                foreach (var prop in upgEl.EnumerateObject())
                {
                    _upgradableItems[prop.Name] = prop.Value.GetString() ?? prop.Name;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading achievement_lists.json: {ex.Message}");
        }
    }

    private static void ReadTokenList(JsonElement root, string propName, List<TokenEntry> target)
    {
        if (!root.TryGetProperty(propName, out var arr)) return;
        foreach (var el in arr.EnumerateArray())
        {
            string token = el.GetProperty("token").GetString() ?? "";
            string name = el.GetProperty("name").GetString() ?? token;
            string biome = el.TryGetProperty("biome", out var bEl) ? (bEl.GetString() ?? "") : "";
            target.Add(new TokenEntry(token, name, biome));
        }
    }

    private static void ReadStatIndexList(JsonElement root, string propName, List<StatIndexEntry> target)
    {
        if (!root.TryGetProperty(propName, out var arr)) return;
        foreach (var el in arr.EnumerateArray())
        {
            string key = el.GetProperty("key").GetString() ?? "";
            int idx = el.GetProperty("statIndex").GetInt32();
            string name = el.GetProperty("name").GetString() ?? key;
            string biome = el.TryGetProperty("biome", out var bEl) ? (bEl.GetString() ?? "") : "";
            target.Add(new StatIndexEntry(key, idx, name, biome));
        }
    }

    private void LoadBuildPieces()
    {
        try
        {
            using var stream = OpenAssetStream("build_pieces.json");
            if (stream == null) return;

            using var doc = JsonDocument.Parse(stream);
            var root = doc.RootElement;

            if (!root.TryGetProperty("pieces", out var piecesEl)) return;

            foreach (var p in piecesEl.EnumerateArray())
            {
                string id = p.GetProperty("id").GetString() ?? "";
                string token = p.GetProperty("token").GetString() ?? "";
                string name = p.GetProperty("name").GetString() ?? id;
                string tool = p.GetProperty("tool").GetString() ?? "Hammer";
                string category = p.GetProperty("category").GetString() ?? "Building";
                string station = p.TryGetProperty("station", out var stEl) ? (stEl.GetString() ?? "") : "";
                string biome = p.TryGetProperty("biome", out var bEl) ? (bEl.GetString() ?? "") : "";
                bool seasonal = p.TryGetProperty("seasonal", out var sEl) && sEl.GetBoolean();

                var resources = new List<BuildPieceResourceRaw>();
                if (p.TryGetProperty("resources", out var resArr))
                {
                    foreach (var r in resArr.EnumerateArray())
                    {
                        string rToken = r.GetProperty("token").GetString() ?? "";
                        string rName = r.GetProperty("name").GetString() ?? rToken;
                        int rAmount = r.GetProperty("amount").GetInt32();
                        string rBiome = r.TryGetProperty("biome", out var rbEl) ? (rbEl.GetString() ?? "") : "";
                        bool noPortal = r.TryGetProperty("noPortal", out var npEl) && npEl.GetBoolean();

                        var prefabs = new List<string>();
                        if (r.TryGetProperty("prefabs", out var pfArr))
                        {
                            foreach (var pf in pfArr.EnumerateArray())
                            {
                                string pfName = pf.GetString() ?? "";
                                if (!string.IsNullOrEmpty(pfName))
                                {
                                    prefabs.Add(pfName);
                                }
                            }
                        }

                        resources.Add(new BuildPieceResourceRaw(rToken, rName, rAmount, rBiome, noPortal, prefabs));
                    }
                }

                _buildPieces.Add(new BuildPieceRaw(id, token, name, tool, category, station, biome, seasonal, resources));
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading build_pieces.json: {ex.Message}");
        }
    }

    private void LoadFoodRecipes()
    {
        try
        {
            using var stream = OpenAssetStream("food_recipes.json");
            if (stream == null) return;

            using var doc = JsonDocument.Parse(stream);
            if (!doc.RootElement.TryGetProperty("foods", out var foodsEl)) return;

            foreach (var f in foodsEl.EnumerateArray())
            {
                string token = f.GetProperty("token").GetString() ?? "";
                string name = f.GetProperty("name").GetString() ?? token;
                string biome = f.TryGetProperty("biome", out var bEl) ? (bEl.GetString() ?? "") : "";
                string station = f.TryGetProperty("station", out var sEl) ? (sEl.GetString() ?? "Cauldron") : "Cauldron";
                int stationLevel = f.TryGetProperty("stationLevel", out var slEl) ? slEl.GetInt32() : 1;
                int health = f.TryGetProperty("health", out var hEl) ? hEl.GetInt32() : 0;
                int stamina = f.TryGetProperty("stamina", out var stEl) ? stEl.GetInt32() : 0;
                int eitr = f.TryGetProperty("eitr", out var eEl) ? eEl.GetInt32() : 0;
                int durationMin = f.TryGetProperty("durationMin", out var dEl) ? dEl.GetInt32() : 20;
                int regen = f.TryGetProperty("regen", out var rEl) ? rEl.GetInt32() : 2;
                string focus = f.TryGetProperty("focus", out var foEl) ? (foEl.GetString() ?? "Health") : "Health";
                string ingredients = f.TryGetProperty("ingredients", out var iEl) ? (iEl.GetString() ?? "") : "";
                string effect = f.TryGetProperty("effect", out var efEl) ? (efEl.GetString() ?? "") : "";

                var recipeTokens = new List<string>();
                if (f.TryGetProperty("recipeTokens", out var rtArr))
                {
                    foreach (var rt in rtArr.EnumerateArray())
                    {
                        string t = rt.GetString() ?? "";
                        if (!string.IsNullOrEmpty(t)) recipeTokens.Add(t);
                    }
                }
                if (recipeTokens.Count == 0 && !string.IsNullOrEmpty(token))
                {
                    recipeTokens.Add(token);
                }

                _foodRecipes.Add(new FoodRecipeRaw(token, recipeTokens, name, biome, station, stationLevel, health, stamina, eitr, durationMin, regen, focus, ingredients, effect));
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading food_recipes.json: {ex.Message}");
        }
    }

    private void LoadForgeIdols()
    {
        try
        {
            using var stream = OpenAssetStream("forge_idols.json");
            if (stream == null) return;

            using var doc = JsonDocument.Parse(stream);
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                var obj = prop.Value;
                string idolPrefab = obj.GetProperty("idolPrefab").GetString() ?? "";
                string idolName = obj.GetProperty("idolName").GetString() ?? idolPrefab;
                int amount = obj.TryGetProperty("amount", out var aEl) ? aEl.GetInt32() : 1;
                if (!string.IsNullOrEmpty(idolPrefab))
                {
                    _forgeIdolsByPrefab[prop.Name] = new ForgeIdolDef(idolPrefab, idolName, Math.Max(1, amount));
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading forge_idols.json: {ex.Message}");
        }
    }
}
