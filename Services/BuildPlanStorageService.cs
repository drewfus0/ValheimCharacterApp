using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ValheimCharacterApp.Models;

namespace ValheimCharacterApp.Services;

public sealed class BuildPlanStorageService
{
    private static readonly Lazy<BuildPlanStorageService> _instance = new(() => new BuildPlanStorageService());
    public static BuildPlanStorageService Instance => _instance.Value;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public string GetStorageFilePath()
    {
        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(localApp))
        {
            localApp = AppContext.BaseDirectory;
        }

        string dir = Path.Combine(localApp, "ValheimCharacterApp");
        if (!Directory.Exists(dir))
        {
            try
            {
                Directory.CreateDirectory(dir);
            }
            catch
            {
                // Fallback to BaseDirectory if LocalApplicationData is restricted
                dir = AppContext.BaseDirectory;
            }
        }

        return Path.Combine(dir, "saved_build_plans.json");
    }

    public List<SavedBuildPlan> LoadSavedPlans()
    {
        string path = GetStorageFilePath();
        if (File.Exists(path))
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var plans = JsonSerializer.Deserialize<List<SavedBuildPlan>>(stream, JsonOptions);
                if (plans != null && plans.Count > 0)
                {
                    return plans;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading saved build plans: {ex.Message}");
            }
        }

        // Initialize with default starter plans
        var defaults = GetDefaultStarterPlans();
        SavePlans(defaults);
        return defaults;
    }

    public void SavePlans(IEnumerable<SavedBuildPlan> plans)
    {
        try
        {
            string path = GetStorageFilePath();
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(plans.ToList(), JsonOptions);
            File.WriteAllText(path, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving build plans: {ex.Message}");
        }
    }

    public static string SerializePlan(SavedBuildPlan plan)
    {
        return JsonSerializer.Serialize(plan, JsonOptions);
    }

    public static SavedBuildPlan? DeserializePlan(string json)
    {
        try
        {
            // First try single plan
            var plan = JsonSerializer.Deserialize<SavedBuildPlan>(json, JsonOptions);
            if (plan != null && !string.IsNullOrWhiteSpace(plan.Name) && plan.Items != null)
            {
                return plan;
            }

            // Alternatively try a list and take first
            var list = JsonSerializer.Deserialize<List<SavedBuildPlan>>(json, JsonOptions);
            if (list != null && list.Count > 0)
            {
                return list[0];
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error deserializing build plan: {ex.Message}");
        }

        return null;
    }

    public static List<SavedBuildPlan> GetDefaultStarterPlans()
    {
        return new List<SavedBuildPlan>
        {
            new()
            {
                Name = "Portal Outpost",
                CreatedAt = DateTime.Now,
                LastModified = DateTime.Now,
                Items = new List<SavedBuildPieceRecord>
                {
                    new() { PieceId = "portal_wood", Quantity = 2 },
                    new() { PieceId = "piece_workbench", Quantity = 1 },
                    new() { PieceId = "piece_chest_wood", Quantity = 2 },
                    new() { PieceId = "piece_groundtorch_wood", Quantity = 2 }
                }
            },
            new()
            {
                Name = "Viking Longhouse",
                CreatedAt = DateTime.Now,
                LastModified = DateTime.Now,
                Items = new List<SavedBuildPieceRecord>
                {
                    new() { PieceId = "woodwall", Quantity = 32 },
                    new() { PieceId = "wood_wall_half", Quantity = 8 },
                    new() { PieceId = "wood_floor", Quantity = 20 },
                    new() { PieceId = "wood_roof_45", Quantity = 24 },
                    new() { PieceId = "wood_roof_top_45", Quantity = 12 },
                    new() { PieceId = "hearth", Quantity = 1 },
                    new() { PieceId = "bed", Quantity = 1 },
                    new() { PieceId = "piece_table", Quantity = 1 },
                    new() { PieceId = "piece_bench01", Quantity = 2 },
                    new() { PieceId = "piece_chest_wood", Quantity = 4 }
                }
            },
            new()
            {
                Name = "Smelting Hub",
                CreatedAt = DateTime.Now,
                LastModified = DateTime.Now,
                Items = new List<SavedBuildPieceRecord>
                {
                    new() { PieceId = "smelter", Quantity = 2 },
                    new() { PieceId = "charcoal_kiln", Quantity = 2 },
                    new() { PieceId = "piece_stonecutter", Quantity = 1 },
                    new() { PieceId = "piece_workbench", Quantity = 1 },
                    new() { PieceId = "piece_chest", Quantity = 4 }
                }
            },
            new()
            {
                Name = "Comfort 17 Quarters",
                CreatedAt = DateTime.Now,
                LastModified = DateTime.Now,
                Items = new List<SavedBuildPieceRecord>
                {
                    new() { PieceId = "piece_bed02", Quantity = 1 },
                    new() { PieceId = "hearth", Quantity = 1 },
                    new() { PieceId = "rug_wolf", Quantity = 1 },
                    new() { PieceId = "rug_deer", Quantity = 1 },
                    new() { PieceId = "rug_fur", Quantity = 1 },
                    new() { PieceId = "piece_banner01", Quantity = 1 },
                    new() { PieceId = "piece_table_round", Quantity = 1 },
                    new() { PieceId = "piece_chair02", Quantity = 1 },
                    new() { PieceId = "ArmorStand", Quantity = 1 },
                    new() { PieceId = "piece_brazierfloor01", Quantity = 1 }
                }
            }
        };
    }
}
