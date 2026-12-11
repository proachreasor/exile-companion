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
            new SettingsViewModel(new JsonSettingsService()));
    }

    [Theory]
    [InlineData("Stash")]
    [InlineData("Trees")]
    public void NavigatingToPlaceholderSection_ShowsPlaceholderWithTitle(string title)
    {
        var main = CreateMain();

        if (title == "Stash")
            main.NavigateToStashCommand.Execute(null);
        else
            main.NavigateToTreesCommand.Execute(null);

        var placeholder = Assert.IsType<PlaceholderViewModel>(main.CurrentViewModel);
        Assert.Equal(title, placeholder.Title);
    }
}
