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
            _subscribedVm = null;
        }

        if (DataContext is MainViewModel vm)
        {
            _subscribedVm = vm;
            vm.StatsFilterResetRequested += OnStatsFilterResetRequested;
            vm.DropCountersFilterResetRequested += OnDropCountersFilterResetRequested;
        }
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