using System;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ValheimCharacterApp.Models;

public sealed partial class CategoryFilterChip : ObservableObject
{
    private static readonly IBrush InactiveBg = new ImmutableSolidColorBrush(Color.Parse("#11161F"));
    private static readonly IBrush InactiveBorder = new ImmutableSolidColorBrush(Color.Parse("#252F3F"));
    private static readonly IBrush InactiveFg = new ImmutableSolidColorBrush(Color.Parse("#64748B"));
    private static readonly IBrush InactiveCheckFg = new ImmutableSolidColorBrush(Color.Parse("#475569"));

    public string Category { get; }
    public string IconRune { get; }
    public IBrush ActiveBackground { get; }
    public IBrush ActiveBorder { get; }
    public IBrush ActiveAccent { get; }
    public Action? OnToggled { get; }

    private bool _suppressCallback;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChipBackground))]
    [NotifyPropertyChangedFor(nameof(ChipBorderBrush))]
    [NotifyPropertyChangedFor(nameof(ChipForeground))]
    [NotifyPropertyChangedFor(nameof(StateIndicator))]
    [NotifyPropertyChangedFor(nameof(StateIndicatorForeground))]
    [NotifyPropertyChangedFor(nameof(ChipOpacity))]
    [NotifyPropertyChangedFor(nameof(ToolTipText))]
    private bool _isSelected = true;

    public CategoryFilterChip(
        string category,
        (string Rune, IBrush Background, IBrush Border, IBrush Accent) palette,
        Action? onToggled = null)
    {
        Category = category;
        IconRune = palette.Rune;
        ActiveBackground = palette.Background;
        ActiveBorder = palette.Border;
        ActiveAccent = palette.Accent;
        OnToggled = onToggled;
    }

    public IBrush ChipBackground => IsSelected ? ActiveBackground : InactiveBg;
    public IBrush ChipBorderBrush => IsSelected ? ActiveBorder : InactiveBorder;
    public IBrush ChipForeground => IsSelected ? ActiveAccent : InactiveFg;
    public string StateIndicator => IsSelected ? "✓" : "○";
    public IBrush StateIndicatorForeground => IsSelected ? ActiveAccent : InactiveCheckFg;
    public double ChipOpacity => IsSelected ? 1.0 : 0.6;
    public string ToolTipText => IsSelected
        ? $"Showing '{Category}' — click to hide"
        : $"Hidden '{Category}' — click to show";

    partial void OnIsSelectedChanged(bool value)
    {
        if (!_suppressCallback)
        {
            OnToggled?.Invoke();
        }
    }

    [RelayCommand]
    private void Toggle()
    {
        IsSelected = !IsSelected;
    }

    /// <summary>
    /// Updates selection state without firing <see cref="OnToggled"/> for each chip during bulk All/None updates.
    /// </summary>
    public void SetSelectedSilent(bool selected)
    {
        _suppressCallback = true;
        try
        {
            IsSelected = selected;
        }
        finally
        {
            _suppressCallback = false;
        }
    }
}
