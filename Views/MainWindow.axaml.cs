using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using ValheimCharacterApp.ViewModels;

namespace ValheimCharacterApp.Views;

public partial class MainWindow : Window
{
    private MainViewModel? _subscribedVm;

    public MainWindow()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_subscribedVm != null)
        {
            _subscribedVm.StatsFilterResetRequested -= OnStatsFilterResetRequested;
            _subscribedVm.DropCountersFilterResetRequested -= OnDropCountersFilterResetRequested;
            _subscribedVm.CenterMapRequested -= OnCenterMapRequested;
            _subscribedVm = null;
        }

        if (DataContext is MainViewModel vm)
        {
            _subscribedVm = vm;
            vm.StatsFilterResetRequested += OnStatsFilterResetRequested;
            vm.DropCountersFilterResetRequested += OnDropCountersFilterResetRequested;
            vm.CenterMapRequested += OnCenterMapRequested;
        }
    }

    private void OnCenterMapRequested(float x, float z)
    {
        SplitMapViewer?.CenterOnWorldPoint(x, z);
        FullMapViewer?.CenterOnWorldPoint(x, z);
    }

    private void OnMapZoomInClick(object? sender, RoutedEventArgs e)
    {
        SplitMapViewer?.ZoomIn();
        FullMapViewer?.ZoomIn();
    }

    private void OnMapZoomOutClick(object? sender, RoutedEventArgs e)
    {
        SplitMapViewer?.ZoomOut();
        FullMapViewer?.ZoomOut();
    }

    private void OnMapResetViewClick(object? sender, RoutedEventArgs e)
    {
        SplitMapViewer?.ResetView();
        FullMapViewer?.ResetView();
    }

    private void OnStatsFilterResetRequested()
    {
        if (StatsScrollViewer != null && StatsScrollViewer.Offset.Y > 0)
        {
            StatsScrollViewer.Offset = default;
        }
    }

    private void OnDropCountersFilterResetRequested()
    {
        if (DropCountersScrollViewer != null && DropCountersScrollViewer.Offset.Y > 0)
        {
            DropCountersScrollViewer.Offset = default;
        }
    }

    private async void CopyBuildList_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        string text = vm.BuildShoppingListText();
        if (string.IsNullOrEmpty(text)) return;

        var topLevel = GetTopLevel(this);
        if (topLevel?.Clipboard != null)
        {
            await topLevel.Clipboard.SetTextAsync(text);
            vm.CopyBuildListNotice = "✓ Copied!";
            await System.Threading.Tasks.Task.Delay(2500);
            if (vm.CopyBuildListNotice == "✓ Copied!")
            {
                vm.CopyBuildListNotice = string.Empty;
            }
        }
    }

    private async void ExportPlan_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        string json = vm.ExportCurrentPlanJson();
        if (string.IsNullOrEmpty(json)) return;

        var topLevel = GetTopLevel(this);
        if (topLevel?.StorageProvider == null) return;

        string planName = !string.IsNullOrWhiteSpace(vm.NewPlanName)
            ? vm.NewPlanName
            : (vm.SelectedBuildPlan?.Name ?? "ValheimBuildPlan");
        string safeName = string.Join("_", planName.Split(System.IO.Path.GetInvalidFileNameChars())).Trim();
        if (string.IsNullOrEmpty(safeName)) safeName = "ValheimBuildPlan";

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export Build Plan (.json)",
            DefaultExtension = "json",
            SuggestedFileName = $"{safeName}.json",
            FileTypeChoices = new List<FilePickerFileType>
            {
                new("JSON Build Plan (*.json)") { Patterns = new[] { "*.json" } }
            }
        });

        if (file != null)
        {
            await using var stream = await file.OpenWriteAsync();
            await using var writer = new System.IO.StreamWriter(stream);
            await writer.WriteAsync(json);
            vm.SavedPlanStatusNotice = $"✓ Exported \"{safeName}.json\"";
        }
    }

    private async void ImportPlan_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;

        var topLevel = GetTopLevel(this);
        if (topLevel?.StorageProvider == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import Build Plan (.json)",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType>
            {
                new("JSON Build Plan (*.json)") { Patterns = new[] { "*.json" } },
                new("All Files (*.*)") { Patterns = new[] { "*.*" } }
            }
        });

        if (files.Count > 0)
        {
            await using var stream = await files[0].OpenReadAsync();
            using var reader = new System.IO.StreamReader(stream);
            string json = await reader.ReadToEndAsync();
            vm.ImportPlanFromJson(json);
        }
    }

    private async void BrowseFile_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = GetTopLevel(this);
        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select Valheim Character Save (.fch)",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType>
            {
                new("Valheim Character Save (*.fch)")
                {
                    Patterns = new[] { "*.fch" }
                },
                new("All Files (*.*)")
                {
                    Patterns = new[] { "*.*" }
                }
            }
        });

        if (files.Count > 0)
        {
            string? localPath = files[0].TryGetLocalPath();
            if (!string.IsNullOrEmpty(localPath) && DataContext is MainViewModel vm)
            {
                vm.LoadCharacterFile(localPath);
            }
        }
    }
}