using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Services;
using System.Diagnostics;

namespace ExileCompanion.Desktop.ViewModels;

/// <summary>
/// Coordinates top-level navigation and game selection state.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    /// <summary>
    /// Gets the list of available games.
    /// </summary>
    public IReadOnlyList<GameId> AvailableGames { get; } =
    [
        GameId.Poe1,
        GameId.Poe2
    ];

    /// <summary>
    /// Gets the application title.
    /// </summary>
    public string ApplicationTitle => "Exile Companion";

    /// <summary>
    /// The dashboard view model.
    /// </summary>
    private readonly DashboardViewModel _dashboardViewModel;

    /// <summary>
    /// The characters view model.
    /// </summary>
    private readonly CharactersViewModel _charactersViewModel;

    /// <summary>
    /// The character detail view model.
    /// </summary>
    private readonly CharacterDetailViewModel _characterDetailViewModel;

    private readonly SettingsViewModel _settingsViewModel;

    private readonly PlaceholderViewModel _stashViewModel = new(
        "Stash",
        "Browse your stash tabs and see their value for the current league.");

    private readonly PassiveTreeViewModel _treesViewModel;

    private readonly CharacterLoadingService _loadingService;

    /// <summary>
    /// Gets the current character-loading status.
    /// </summary>
    public string GameLoadingStatus => _loadingService.StatusMessage;

    [ObservableProperty]
    private string _gameLoadingError = string.Empty;

    [ObservableProperty]
    private string _favoritesLoadingError = string.Empty;

    /// <summary>
    /// Backing field for the selected game.
    /// </summary>
    [ObservableProperty]
    private GameId _selectedGame = GameId.Poe1;

    /// <summary>
    /// Backing field for the current active view model.
    /// </summary>
    [ObservableProperty]
    private ObservableObject _currentViewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModel"/> class.
    /// </summary>
    /// <param name="dashboardViewModel">The dashboard view model.</param>
    /// <param name="charactersViewModel">The characters view model.</param>
    /// <param name="characterDetailViewModel">The character detail view model.</param>
    /// <param name="loadingService">The character loading service.</param>
    /// <param name="settingsViewModel">The settings view model.</param>
    /// <param name="treesViewModel">The passive tree view model.</param>
    public MainViewModel(
        DashboardViewModel dashboardViewModel,
        CharactersViewModel charactersViewModel,
        CharacterDetailViewModel characterDetailViewModel,
        CharacterLoadingService loadingService,
        SettingsViewModel settingsViewModel,
        PassiveTreeViewModel treesViewModel)
    {
        _treesViewModel = treesViewModel;
        _settingsViewModel = settingsViewModel;
        _dashboardViewModel = dashboardViewModel;
        _charactersViewModel = charactersViewModel;
        _charactersViewModel.CharacterSelected = NavigateToCharacterDetail;
        _characterDetailViewModel = characterDetailViewModel;
        _loadingService = loadingService;
        _loadingService.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CharacterLoadingService.StatusMessage))
                OnPropertyChanged(nameof(GameLoadingStatus));
        };
        CurrentViewModel = _dashboardViewModel;
    }

    /// <summary>
    /// Navigates to the dashboard view.
    /// </summary>
    [RelayCommand]
    private void NavigateToDashboard()
    {
        CurrentViewModel = _dashboardViewModel;
    }

    /// <summary>
    /// Navigates to the characters view.
    /// </summary>
    [RelayCommand]
    private void NavigateToCharacters()
    {
        _charactersViewModel.SelectedCharacter = null;
        CurrentViewModel = _charactersViewModel;
    }

    /// <summary>
    /// Navigates to the stash section.
    /// </summary>
    [RelayCommand]
    private void NavigateToStash()
    {
        CurrentViewModel = _stashViewModel;
    }

    /// <summary>
    /// Navigates to the trees section.
    /// </summary>
    [RelayCommand]
    private async Task NavigateToTreesAsync()
    {
        CurrentViewModel = _treesViewModel;
        await _treesViewModel.ShowGameAsync(SelectedGame);
    }

    /// <summary>
    /// Navigates to the settings view, refreshing it from saved settings.
    /// </summary>
    [RelayCommand]
    private async Task NavigateToSettingsAsync()
    {
        try
        {
            await _settingsViewModel.LoadAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Loading settings failed: {ex}");
            _settingsViewModel.ErrorMessage = $"Could not load settings: {ex.Message}";
        }

        CurrentViewModel = _settingsViewModel;
    }

    /// <summary>
    /// Navigates to the character detail view for a selected character.
    /// </summary>
    /// <param name="character">The selected character.</param>
    private void NavigateToCharacterDetail(Character character)
    {
        _characterDetailViewModel.LoadCharacter(character);
        CurrentViewModel = _characterDetailViewModel;
    }

    /// <summary>
    /// Handles game selection changes and starts async loading for the selected game.
    /// </summary>
    /// <param name="value">The selected game identifier.</param>
    async partial void OnSelectedGameChanged(GameId value)
    {
        try
        {
            GameLoadingError = string.Empty;
            if (CurrentViewModel == _treesViewModel)
                _ = _treesViewModel.ShowGameAsync(value);
            if (CurrentViewModel == _characterDetailViewModel)
            {
                _characterDetailViewModel.SelectedCharacter = null;
                _charactersViewModel.SelectedCharacter = null;
                CurrentViewModel = _charactersViewModel;
            }

            await _loadingService.SelectGameAsync(value);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Game selection failed: {ex}");
            if (SelectedGame == value)
                GameLoadingError = $"Game selection failed: {ex.Message}";
        }
    }

    public Task LoadSelectedGameAsync(CancellationToken cancellationToken = default)
    {
        return _loadingService.SelectGameAsync(SelectedGame, cancellationToken);
    }
}


