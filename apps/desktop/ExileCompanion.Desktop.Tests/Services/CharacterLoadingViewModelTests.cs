using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Repositories;
using ExileCompanion.Desktop.Services;
using ExileCompanion.Desktop.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace ExileCompanion.Desktop.Tests.Services;

public class CharacterLoadingViewModelTests
{
    private sealed class Repository : ICharacterRepository
    {
        public Func<GameId, CancellationToken, Task<IReadOnlyList<Character>>> Get { get; set; } =
            (_, _) => Task.FromResult<IReadOnlyList<Character>>([]);

        public Task<IReadOnlyList<Character>> GetCharactersAsync(GameId gameId, CancellationToken cancellationToken = default) =>
            Get(gameId, cancellationToken);
    }

    private sealed class Cache : ICharacterCache
    {
        public IReadOnlyList<Character> Poe1 { get; set; } = [];
        public IReadOnlyList<Character> Poe2 { get; set; } = [];
        public int Saves { get; private set; }

        public Task<IReadOnlyList<Character>> LoadAsync(GameId gameId, CancellationToken cancellationToken = default) =>
            Task.FromResult(gameId == GameId.Poe1 ? Poe1 : Poe2);

        public Task SaveAsync(GameId gameId, IReadOnlyList<Character> characters, CancellationToken cancellationToken = default)
        {
            Saves++;
            return Task.CompletedTask;
        }
    }

    private static Character CharacterFor(GameId game, string id) => new(id, id, game, "Class", 1, "Standard");

    private static Task OnDispatcherAsync(Func<Task> test)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            dispatcher.BeginInvoke(new Action(async () =>
            {
                try
                {
                    await test();
                    completion.SetResult();
                }
                catch (Exception ex)
                {
                    completion.SetException(ex);
                }
                finally
                {
                    dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
                }
            }));
            Dispatcher.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    [Fact]
    public Task GameSelection_LeavesDetailAndCannotApplyOldResults() => OnDispatcherAsync(async () =>
    {
        var oldCharacter = CharacterFor(GameId.Poe1, "old");
        var newCharacter = CharacterFor(GameId.Poe2, "new");
        var oldRequest = new TaskCompletionSource<IReadOnlyList<Character>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var repository = new Repository
        {
            Get = (game, _) => game == GameId.Poe1
                ? oldRequest.Task
                : Task.FromResult<IReadOnlyList<Character>>([newCharacter])
        };
        var cache = new Cache { Poe1 = [oldCharacter], Poe2 = [newCharacter] };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);
        var list = new CharactersViewModel(characters, loading);
        var dashboard = new DashboardViewModel(characters);
        var detail = new CharacterDetailViewModel(new FavoritesService());
        var main = new MainViewModel(dashboard, list, detail, loading, new SettingsViewModel(new JsonSettingsService()),
            new PassiveTreeViewModel(new PassiveTreeService(new System.Net.Http.HttpClient())));

        Task initial = main.LoadSelectedGameAsync();
        list.SelectedCharacter = oldCharacter;
        Assert.Same(detail, main.CurrentViewModel);
        main.SelectedGame = GameId.Poe2;
        Assert.Same(list, main.CurrentViewModel);
        Assert.Null(detail.SelectedCharacter);
        Assert.Equal(GameId.Poe2, characters.CurrentGame);
        Assert.Equal(newCharacter, Assert.Single(list.Characters));
        Assert.Equal(1, dashboard.CharacterCount);

        oldRequest.SetResult([oldCharacter]);
        await initial;
        Assert.Equal(newCharacter, Assert.Single(list.Characters));
        Assert.Equal(loading.StatusMessage, main.GameLoadingStatus);
        Assert.Equal(loading.StatusMessage, list.StatusMessage);
    });

    [Fact]
    public Task RefreshCommand_DisablesOverlapAndCancellationPreservesDisplayedCharacters() => OnDispatcherAsync(async () =>
    {
        var cached = CharacterFor(GameId.Poe2, "cached");
        var pending = new TaskCompletionSource<IReadOnlyList<Character>>(TaskCreationOptions.RunContinuationsAsynchronously);
        GameId? requested = null;
        var repository = new Repository();
        var cache = new Cache { Poe2 = [cached] };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);
        var list = new CharactersViewModel(characters, loading);
        await loading.SelectGameAsync(GameId.Poe2);
        characters.ReplaceCharacters(GameId.Poe2, [cached]);
        int savesBeforeRefresh = cache.Saves;
        repository.Get = (game, _) => { requested = game; return pending.Task; };

        Task refresh = list.RefreshCharactersCommand.ExecuteAsync(null);
        Assert.False(list.RefreshCharactersCommand.CanExecute(null));
        Assert.Equal(GameId.Poe2, requested);
        list.RefreshCharactersCommand.Cancel();
        pending.SetResult([CharacterFor(GameId.Poe2, "fresh")]);
        await refresh;
        Assert.True(list.RefreshCharactersCommand.CanExecute(null));
        Assert.Equal(cached, Assert.Single(list.Characters));
        Assert.Equal(savesBeforeRefresh, cache.Saves);
        Assert.Contains("canceled", list.StatusMessage);
    });
}
