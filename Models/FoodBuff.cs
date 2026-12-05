using Avalonia.Media.Imaging;

namespace ValheimCharacterApp.Models;

public sealed class FoodBuff
{
    public string FoodName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public float RemainingSeconds { get; set; }

    public float HealthBonus { get; set; }
    public float StaminaBonus { get; set; }
    public float EitrBonus { get; set; }

    public string DurationDisplay => $"{RemainingSeconds / 60f:0.0} min";
    public Bitmap? IconBitmap => Services.GameIconService.GetItemIcon(FoodName, DisplayName);
    public bool HasIcon => IconBitmap != null;
}
