using System;
using System.Collections.Generic;

namespace ValheimCharacterApp.Models;

public sealed class CompendiumData
{
    public List<string> KnownBiomes { get; set; } = new();
    public List<string> KnownRecipes { get; set; } = new();
    public List<string> KnownMaterials { get; set; } = new();
    public List<string> ShownTutorials { get; set; } = new();
    public List<string> Uniques { get; set; } = new();
    public List<string> Trophies { get; set; } = new();

    public Dictionary<string, int> KnownStations { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> KnownTexts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
