using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Services;
using System.Diagnostics;

namespace ExileCompanion.Desktop.ViewModels;

/// <summary>
/// Edits and saves the persisted <see cref="AppSettings"/>.
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;

    /// <summary>
    /// Gets the data source options.
    /// </summary>
    public IReadOnlyList<DataSourceMode> DataSources { get; } =
    [
        DataSourceMode.Fixture,
        DataSourceMode.Live
    ];

    [ObservableProperty]
    private string _apiBaseUrl = AppSettings.Default.ApiBaseUrl;

    [ObservableProperty]
    private DataSourceMode _dataSource = AppSettings.Default.DataSource;

    [ObservableProperty]
    private string _league = AppSettings.Default.League;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsViewModel"/> class.
    /// </summary>
    /// <param name="settingsService">The settings store.</param>
    public SettingsViewModel(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    /// <summary>
    /// Loads the saved settings into the editable fields.
    /// </summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        AppSettings settings = await _settingsService.LoadAsync(cancellationToken);
        ApiBaseUrl = settings.ApiBaseUrl;
        DataSource = settings.DataSource;
        League = settings.League;
        StatusMessage = string.Empty;
        ErrorMessage = string.Empty;
    }

    /// <summary>
    /// Validates and saves the edited settings. The selected game is preserved.
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        StatusMessage = string.Empty;
        ErrorMessage = string.Empty;

        string url = ApiBaseUrl.Trim();
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            ErrorMessage = "API URL must be a valid http or https address.";
            return;
        }

        string league = League.Trim();
        if (league.Length == 0)
        {
            ErrorMessage = "League cannot be empty.";
            return;
        }

        try
        {
            AppSettings current = await _settingsService.LoadAsync();
            // Base addresses need a trailing slash for relative request paths to resolve correctly.
            string normalizedUrl = url.EndsWith('/') ? url : url + "/";
            await _settingsService.SaveAsync(current with
            {
                ApiBaseUrl = normalizedUrl,
                DataSource = DataSource,
                League = league
            });

            ApiBaseUrl = normalizedUrl;
            League = league;
            StatusMessage = "Saved. Restart the app for changes to take effect.";
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Saving settings failed: {ex}");
            ErrorMessage = $"Could not save settings: {ex.Message}";
        }
    }

    /// <summary>
    /// Restores the default values in the editor without saving them.
    /// </summary>
    [RelayCommand]
    private void ResetToDefaults()
    {
        ApiBaseUrl = AppSettings.Default.ApiBaseUrl;
        DataSource = AppSettings.Default.DataSource;
        League = AppSettings.Default.League;
        StatusMessage = "Defaults restored. Save to keep them.";
        ErrorMessage = string.Empty;
    }
}
