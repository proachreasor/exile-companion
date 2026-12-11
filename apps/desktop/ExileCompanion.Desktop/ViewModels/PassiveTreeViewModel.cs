using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Services;
using System.Diagnostics;

namespace ExileCompanion.Desktop.ViewModels;

public partial class PassiveTreeViewModel(PassiveTreeService service) : ObservableObject
{
    private GameId _game = GameId.Poe1;

    [ObservableProperty] private PassiveTree? _tree;
    [ObservableProperty] private PassiveNode? _selectedNode;
    [ObservableProperty] private string _status = "Select Path of Exile 2 to view its passive tree.";
    [ObservableProperty] private string _error = string.Empty;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _isPoe2;

    public async Task ShowGameAsync(GameId game)
    {
        _game = game;
        IsPoe2 = game == GameId.Poe2;
        SelectedNode = null;
        if (!IsPoe2)
        {
            Status = "The Path of Exile 1 tree is not available yet. Select Path of Exile 2 to view its passive tree.";
            Error = string.Empty;
            return;
        }
        if (Tree is not null)
        {
            Status = "PoE2 passive tree. Drag to pan, scroll to zoom, and click a node for details.";
            return;
        }
        if (!IsLoading)
            await RefreshAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (!IsPoe2 || IsLoading)
            return;
        IsLoading = true;
        Error = string.Empty;
        Status = "Loading the official PoE2 passive tree...";
        try
        {
            var tree = await service.LoadAsync();
            Tree = tree;
            SelectedNode = null;
            if (_game == GameId.Poe2)
                Status = "PoE2 passive tree. Drag to pan, scroll to zoom, and click a node for details.";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or System.IO.IOException or System.IO.InvalidDataException or System.Text.Json.JsonException or TaskCanceledException)
        {
            Debug.WriteLine($"Loading passive tree failed: {ex}");
            if (_game == GameId.Poe2)
            {
                Error = $"Could not load the passive tree: {ex.Message}";
                Status = Tree is null ? "Try Refresh when a connection is available." : "Showing the previously loaded tree.";
            }
        }
        finally
        {
            IsLoading = false;
        }
    }
}
