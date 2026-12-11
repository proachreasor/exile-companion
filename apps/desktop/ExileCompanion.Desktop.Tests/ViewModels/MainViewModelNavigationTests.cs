using ExileCompanion.Desktop.Services;
using ExileCompanion.Desktop.ViewModels;
using System;
using System.IO;

namespace ExileCompanion.Desktop.Tests.ViewModels;

public class MainViewModelNavigationTests
{
    private static MainViewModel CreateMain()
    {
        var repository = new Repositories.FakeCharacterRepository();
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, new JsonCharacterCache(
            Path.Combine(Path.GetTempPath(), "ExileCompanionTests", Guid.NewGuid().ToString())));
        var detail = new CharacterDetailViewModel(new FavoritesService());
        return new MainViewModel(
            new DashboardViewModel(characters),
            new CharactersViewModel(characters, loading),
            detail,
            loading,
            new SettingsViewModel(new JsonSettingsService()),
            new PassiveTreeViewModel(new PassiveTreeService(new System.Net.Http.HttpClient())));
    }

    [Fact]
    public void NavigatingToStash_ShowsPlaceholder()
    {
        var main = CreateMain();
        main.NavigateToStashCommand.Execute(null);
        var placeholder = Assert.IsType<PlaceholderViewModel>(main.CurrentViewModel);
        Assert.Equal("Stash", placeholder.Title);
    }

    [Fact]
    public async System.Threading.Tasks.Task NavigatingToTrees_ShowsPoe1UnavailableMessage()
    {
        var main = CreateMain();
        await main.NavigateToTreesCommand.ExecuteAsync(null);
        var tree = Assert.IsType<PassiveTreeViewModel>(main.CurrentViewModel);
        Assert.False(tree.IsPoe2);
        Assert.Contains("not available", tree.Status);
    }
}
