using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.tools.serialization;
using System.IO;
using System.Text.Json;

namespace ExileCompanion.Desktop.Services;

/// <summary>
/// Stores <see cref="AppSettings"/> as a JSON file under the local application data folder.
/// </summary>
public sealed class JsonSettingsService(string? settingsDirectory = null) : ISettingsService
{
    private readonly string _filePath = Path.Combine(
        settingsDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ExileCompanion"),
        "settings.json");
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    /// <inheritdoc />
    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
            return AppSettings.Default;

        try
        {
            string json = await File.ReadAllTextAsync(_filePath, cancellationToken);
            var loaded = JsonSerializer.Deserialize<PartialSettings>(json, CharacterJsonOptions.Default);
            return Normalize(loaded);
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            // A corrupt or locked settings file must not prevent the app from starting.
            return AppSettings.Default;
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        await _saveLock.WaitAsync(cancellationToken);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            string json = JsonSerializer.Serialize(settings, CharacterJsonOptions.Default);
            string tempPath = _filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                await File.WriteAllTextAsync(tempPath, json, cancellationToken);
                File.Move(tempPath, _filePath, overwrite: true);
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }
        finally
        {
            _saveLock.Release();
        }
    }

    // Missing or invalid values fall back to defaults so older files keep working as settings grow.
    private static AppSettings Normalize(PartialSettings? loaded)
    {
        var defaults = AppSettings.Default;
        if (loaded is null)
            return defaults;

        string apiBaseUrl = Uri.TryCreate(loaded.ApiBaseUrl, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? loaded.ApiBaseUrl!
                : defaults.ApiBaseUrl;

        return new AppSettings(
            apiBaseUrl,
            loaded.DataSource ?? defaults.DataSource,
            loaded.SelectedGame ?? defaults.SelectedGame,
            string.IsNullOrWhiteSpace(loaded.League) ? defaults.League : loaded.League);
    }

    private sealed record PartialSettings(
        string? ApiBaseUrl,
        DataSourceMode? DataSource,
        GameId? SelectedGame,
        string? League);
}
