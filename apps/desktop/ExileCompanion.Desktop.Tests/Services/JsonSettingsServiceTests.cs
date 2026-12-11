using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Services;
using System;
using System.IO;
using System.Threading.Tasks;

namespace ExileCompanion.Desktop.Tests.Services;

public class JsonSettingsServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "ExileCompanionTests",
        Guid.NewGuid().ToString());

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task LoadAsync_ReturnsDefaultsWhenFileIsMissing()
    {
        var service = new JsonSettingsService(_directory);

        Assert.Equal(AppSettings.Default, await service.LoadAsync());
    }

    [Fact]
    public async Task SaveAndLoad_RoundTripsSettings()
    {
        var service = new JsonSettingsService(_directory);
        var settings = new AppSettings("https://example.test/", DataSourceMode.Live, GameId.Poe2, "Mercenaries");

        await service.SaveAsync(settings);

        Assert.Equal(settings, await service.LoadAsync());
    }

    [Fact]
    public async Task LoadAsync_ReturnsDefaultsWhenFileIsCorrupt()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), "{ not json");
        var service = new JsonSettingsService(_directory);

        Assert.Equal(AppSettings.Default, await service.LoadAsync());
    }

    [Fact]
    public async Task LoadAsync_FillsMissingAndInvalidValuesWithDefaults()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(
            Path.Combine(_directory, "settings.json"),
            """{ "apiBaseUrl": "not a url", "dataSource": "live", "league": " " }""");
        var service = new JsonSettingsService(_directory);

        var loaded = await service.LoadAsync();

        Assert.Equal(AppSettings.Default.ApiBaseUrl, loaded.ApiBaseUrl);
        Assert.Equal(DataSourceMode.Live, loaded.DataSource);
        Assert.Equal(AppSettings.Default.SelectedGame, loaded.SelectedGame);
        Assert.Equal(AppSettings.Default.League, loaded.League);
    }
}
