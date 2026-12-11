using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Services;
using ExileCompanion.Desktop.ViewModels;
using System;
using System.IO;
using System.Threading.Tasks;

namespace ExileCompanion.Desktop.Tests.ViewModels;

public class SettingsViewModelTests : IDisposable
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
    public async Task LoadAsync_PopulatesFieldsFromSavedSettings()
    {
        var service = new JsonSettingsService(_directory);
        await service.SaveAsync(new AppSettings("https://example.test/", DataSourceMode.Live, GameId.Poe2, "Mercenaries"));
        var viewModel = new SettingsViewModel(service);

        await viewModel.LoadAsync();

        Assert.Equal("https://example.test/", viewModel.ApiBaseUrl);
        Assert.Equal(DataSourceMode.Live, viewModel.DataSource);
        Assert.Equal("Mercenaries", viewModel.League);
    }

    [Fact]
    public async Task Save_PersistsEditsAndPreservesSelectedGame()
    {
        var service = new JsonSettingsService(_directory);
        await service.SaveAsync(AppSettings.Default with { SelectedGame = GameId.Poe2 });
        var viewModel = new SettingsViewModel(service)
        {
            ApiBaseUrl = " https://example.test ",
            DataSource = DataSourceMode.Live,
            League = " Mercenaries "
        };

        await viewModel.SaveCommand.ExecuteAsync(null);

        var saved = await service.LoadAsync();
        Assert.Equal("https://example.test/", saved.ApiBaseUrl);
        Assert.Equal(DataSourceMode.Live, saved.DataSource);
        Assert.Equal("Mercenaries", saved.League);
        Assert.Equal(GameId.Poe2, saved.SelectedGame);
        Assert.Equal(string.Empty, viewModel.ErrorMessage);
        Assert.NotEqual(string.Empty, viewModel.StatusMessage);
    }

    [Theory]
    [InlineData("not a url", "Standard")]
    [InlineData("ftp://example.test/", "Standard")]
    [InlineData("https://example.test/", "  ")]
    public async Task Save_RejectsInvalidInputWithoutWriting(string url, string league)
    {
        var service = new JsonSettingsService(_directory);
        var viewModel = new SettingsViewModel(service) { ApiBaseUrl = url, League = league };

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.NotEqual(string.Empty, viewModel.ErrorMessage);
        Assert.False(File.Exists(Path.Combine(_directory, "settings.json")));
    }

    [Fact]
    public void ResetToDefaults_RestoresDefaultValues()
    {
        var viewModel = new SettingsViewModel(new JsonSettingsService(_directory))
        {
            ApiBaseUrl = "https://example.test/",
            DataSource = DataSourceMode.Live,
            League = "Mercenaries"
        };

        viewModel.ResetToDefaultsCommand.Execute(null);

        Assert.Equal(AppSettings.Default.ApiBaseUrl, viewModel.ApiBaseUrl);
        Assert.Equal(AppSettings.Default.DataSource, viewModel.DataSource);
        Assert.Equal(AppSettings.Default.League, viewModel.League);
    }
}
