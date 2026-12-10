using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Repositories;
using ExileCompanion.Desktop.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ExileCompanion.Desktop.Tests.Services;

public class CharacterLoadingServiceTests
{
    private static Character CharacterFor(GameId game, string id) =>
        new(id, id, game, "Class", 42, "Standard");

    private sealed class Repository : ICharacterRepository
    {
        public Func<GameId, CancellationToken, Task<IReadOnlyList<Character>>> Get { get; set; } =
            (_, _) => Task.FromResult<IReadOnlyList<Character>>([]);

        public Task<IReadOnlyList<Character>> GetCharactersAsync(GameId gameId, CancellationToken cancellationToken = default) =>
            Get(gameId, cancellationToken);
    }

    private sealed class Cache : ICharacterCache
    {
        public Func<GameId, CancellationToken, Task<IReadOnlyList<Character>>> Load { get; set; } =
            (_, _) => Task.FromResult<IReadOnlyList<Character>>([]);
        public Func<GameId, IReadOnlyList<Character>, CancellationToken, Task> Save { get; set; } =
            (_, _, _) => Task.CompletedTask;

        public Task<IReadOnlyList<Character>> LoadAsync(GameId gameId, CancellationToken cancellationToken = default) =>
            Load(gameId, cancellationToken);

        public Task SaveAsync(GameId gameId, IReadOnlyList<Character> characters, CancellationToken cancellationToken = default) =>
            Save(gameId, characters, cancellationToken);
    }

    private static TaskCompletionSource<IReadOnlyList<Character>> Pending() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact]
    public async Task Selection_DisplaysCacheBeforeRepositoryCompletes_ThenReplacesAndPersists()
    {
        var cached = CharacterFor(GameId.Poe1, "cached");
        var fresh = CharacterFor(GameId.Poe1, "fresh");
        var pending = Pending();
        var repository = new Repository { Get = (_, _) => pending.Task };
        GameId? savedGame = null;
        IReadOnlyList<Character>? saved = null;
        var cache = new Cache
        {
            Load = (_, _) => Task.FromResult<IReadOnlyList<Character>>([cached]),
            Save = (game, characters, _) => { savedGame = game; saved = characters; return Task.CompletedTask; }
        };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);

        Task task = loading.SelectGameAsync(GameId.Poe1);
        Assert.Equal(cached, Assert.Single(characters.Characters));
        Assert.Equal(CharacterLoadingState.Refreshing, loading.State);
        Assert.False(task.IsCompleted);

        pending.SetResult([fresh]);
        await task;
        Assert.Equal(fresh, Assert.Single(characters.Characters));
        Assert.Equal(GameId.Poe1, savedGame);
        Assert.Equal(fresh, Assert.Single(saved!));
        Assert.Equal(CharacterLoadingState.Fresh, loading.State);
    }

    [Fact]
    public async Task Selection_ReportsLoadingCacheWhileCacheIsPending()
    {
        var pending = Pending();
        var repository = new Repository();
        var cache = new Cache { Load = (_, _) => pending.Task };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);

        Task task = loading.SelectGameAsync(GameId.Poe2);
        Assert.Equal(GameId.Poe2, characters.CurrentGame);
        Assert.Equal(CharacterLoadingState.LoadingCache, loading.State);
        pending.SetResult([]);
        await task;
        Assert.Equal(CharacterLoadingState.Fresh, loading.State);
    }

    [Fact]
    public async Task RepositoryFailure_PreservesCacheAndReportsOffline()
    {
        var cached = CharacterFor(GameId.Poe1, "cached");
        var repository = new Repository { Get = (_, _) => Task.FromException<IReadOnlyList<Character>>(new HttpRequestException("offline")) };
        bool saved = false;
        var cache = new Cache
        {
            Load = (_, _) => Task.FromResult<IReadOnlyList<Character>>([cached]),
            Save = (_, _, _) => { saved = true; return Task.CompletedTask; }
        };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);

        await loading.SelectGameAsync(GameId.Poe1);
        Assert.Equal(cached, Assert.Single(characters.Characters));
        Assert.Equal(CharacterLoadingState.Offline, loading.State);
        Assert.Contains("offline", loading.StatusMessage);
        Assert.False(saved);
    }

    [Fact]
    public async Task MissingCacheAndRepositoryFailure_ReportEmpty()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ExileCompanionTests", Guid.NewGuid().ToString());
        var repository = new Repository { Get = (_, _) => Task.FromException<IReadOnlyList<Character>>(new HttpRequestException("offline")) };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, new JsonCharacterCache(directory));

        await loading.SelectGameAsync(GameId.Poe1);
        Assert.Empty(characters.Characters);
        Assert.Equal(CharacterLoadingState.Empty, loading.State);
        Assert.Contains("offline", loading.StatusMessage);
    }

    [Fact]
    public async Task CorruptCacheAndRepositoryFailure_ReportBothErrorsWithoutCrashing()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ExileCompanionTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "poe1-characters.json"), "{ invalid json }");
            var repository = new Repository { Get = (_, _) => Task.FromException<IReadOnlyList<Character>>(new HttpRequestException("offline")) };
            var characters = new CharacterService(repository);
            var loading = new CharacterLoadingService(characters, repository, new JsonCharacterCache(directory));

            await loading.SelectGameAsync(GameId.Poe1);
            Assert.Empty(characters.Characters);
            Assert.Equal(CharacterLoadingState.Empty, loading.State);
            Assert.Contains("Cache read failed", loading.StatusMessage);
            Assert.Contains("offline", loading.StatusMessage);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task CacheSaveFailure_PreservesFreshCharacters()
    {
        var fresh = CharacterFor(GameId.Poe1, "fresh");
        var repository = new Repository { Get = (_, _) => Task.FromResult<IReadOnlyList<Character>>([fresh]) };
        var cache = new Cache { Save = (_, _, _) => Task.FromException(new IOException("disk full")) };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);

        await loading.SelectGameAsync(GameId.Poe1);
        Assert.Equal(fresh, Assert.Single(characters.Characters));
        Assert.Equal(CharacterLoadingState.CacheSaveFailed, loading.State);
        Assert.Contains("disk full", loading.StatusMessage);
    }

    [Fact]
    public async Task Refresh_UsesSelectedGameAndPreservesCurrentCharactersOnFailure()
    {
        var cached = CharacterFor(GameId.Poe2, "cached");
        GameId? requested = null;
        var repository = new Repository { Get = (game, _) => { requested = game; return Task.FromResult<IReadOnlyList<Character>>([cached]); } };
        var cache = new Cache();
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);
        await loading.SelectGameAsync(GameId.Poe2);
        repository.Get = (game, _) => { requested = game; return Task.FromException<IReadOnlyList<Character>>(new HttpRequestException("offline")); };

        await loading.RefreshAsync();
        Assert.Equal(GameId.Poe2, requested);
        Assert.Equal(cached, Assert.Single(characters.Characters));
        Assert.Equal(CharacterLoadingState.Offline, loading.State);
    }

    [Fact]
    public async Task Refresh_ReplacesAndPersistsCharactersForSelectedGame()
    {
        var old = CharacterFor(GameId.Poe2, "old");
        var fresh = CharacterFor(GameId.Poe2, "fresh");
        var repository = new Repository { Get = (_, _) => Task.FromResult<IReadOnlyList<Character>>([old]) };
        GameId? savedGame = null;
        IReadOnlyList<Character>? saved = null;
        var cache = new Cache { Save = (game, items, _) => { savedGame = game; saved = items; return Task.CompletedTask; } };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);
        await loading.SelectGameAsync(GameId.Poe2);
        repository.Get = (_, _) => Task.FromResult<IReadOnlyList<Character>>([fresh]);

        await loading.RefreshAsync();
        Assert.Equal(fresh, Assert.Single(characters.Characters));
        Assert.Equal(GameId.Poe2, savedGame);
        Assert.Equal(fresh, Assert.Single(saved!));
        Assert.Equal(CharacterLoadingState.Fresh, loading.State);
    }

    [Fact]
    public async Task SwitchingGames_IgnoresOldRepositoryEvenWhenItIgnoresCancellation()
    {
        var oldCached = CharacterFor(GameId.Poe1, "old cached");
        var newCached = CharacterFor(GameId.Poe2, "new cached");
        var oldFresh = CharacterFor(GameId.Poe1, "old fresh");
        var newFresh = CharacterFor(GameId.Poe2, "new fresh");
        var oldRequest = Pending();
        var newRequest = Pending();
        var repository = new Repository { Get = (game, _) => game == GameId.Poe1 ? oldRequest.Task : newRequest.Task };
        var saves = new List<GameId>();
        var cache = new Cache
        {
            Load = (game, _) => Task.FromResult<IReadOnlyList<Character>>(game == GameId.Poe1 ? [oldCached] : [newCached]),
            Save = (game, _, _) => { saves.Add(game); return Task.CompletedTask; }
        };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);

        Task oldTask = loading.SelectGameAsync(GameId.Poe1);
        Task newTask = loading.SelectGameAsync(GameId.Poe2);
        Assert.Equal(newCached, Assert.Single(characters.Characters));
        Assert.Equal(GameId.Poe2, characters.CurrentGame);
        oldRequest.SetResult([oldFresh]);
        await oldTask;
        Assert.Equal(newCached, Assert.Single(characters.Characters));
        Assert.Equal(CharacterLoadingState.Refreshing, loading.State);
        newRequest.SetResult([newFresh]);
        await newTask;
        Assert.Equal(newFresh, Assert.Single(characters.Characters));
        Assert.Equal(GameId.Poe2, Assert.Single(saves));
    }

    [Fact]
    public async Task SwitchingGames_IgnoresOldCacheEvenWhenItIgnoresCancellation()
    {
        var oldCache = Pending();
        var newCharacter = CharacterFor(GameId.Poe2, "new");
        var repository = new Repository { Get = (_, _) => Task.FromResult<IReadOnlyList<Character>>([newCharacter]) };
        var cache = new Cache { Load = (game, _) => game == GameId.Poe1 ? oldCache.Task : Task.FromResult<IReadOnlyList<Character>>([]) };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);

        Task oldTask = loading.SelectGameAsync(GameId.Poe1);
        await loading.SelectGameAsync(GameId.Poe2);
        oldCache.SetResult([CharacterFor(GameId.Poe1, "old")]);
        await oldTask;
        Assert.Equal(newCharacter, Assert.Single(characters.Characters));
        Assert.Equal(GameId.Poe2, characters.CurrentGame);
        Assert.Equal(CharacterLoadingState.Fresh, loading.State);
    }

    [Fact]
    public async Task Cancellation_PreventsPendingResultsFromChangingCharactersOrCache()
    {
        var cached = CharacterFor(GameId.Poe1, "cached");
        var pending = Pending();
        var repository = new Repository { Get = (_, _) => pending.Task };
        bool saved = false;
        var cache = new Cache
        {
            Load = (_, _) => Task.FromResult<IReadOnlyList<Character>>([cached]),
            Save = (_, _, _) => { saved = true; return Task.CompletedTask; }
        };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);
        using var cancellation = new CancellationTokenSource();

        Task task = loading.SelectGameAsync(GameId.Poe1, cancellation.Token);
        cancellation.Cancel();
        pending.SetResult([CharacterFor(GameId.Poe1, "fresh")]);
        await task;
        Assert.Equal(cached, Assert.Single(characters.Characters));
        Assert.Equal(CharacterLoadingState.Offline, loading.State);
        Assert.Contains("canceled", loading.StatusMessage);
        Assert.False(saved);
    }

    [Fact]
    public async Task MismatchedCacheAndRepositoryData_AreRejected()
    {
        var wrong = CharacterFor(GameId.Poe1, "wrong");
        var repository = new Repository { Get = (_, _) => Task.FromResult<IReadOnlyList<Character>>([wrong]) };
        var cache = new Cache { Load = (_, _) => Task.FromResult<IReadOnlyList<Character>>([wrong]) };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);

        await loading.SelectGameAsync(GameId.Poe2);
        Assert.Empty(characters.Characters);
        Assert.Equal(GameId.Poe2, characters.CurrentGame);
        Assert.Equal(CharacterLoadingState.Empty, loading.State);
        Assert.Contains("Cache read failed", loading.StatusMessage);
    }

    [Fact]
    public async Task CorruptCache_IsReplacedAfterSuccessfulRefresh()
    {
        string directory = Path.Combine(Path.GetTempPath(), "ExileCompanionTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "poe1-characters.json"), "[{\"gameId\":\"poe1\"}]");
            var fresh = CharacterFor(GameId.Poe1, "fresh");
            var repository = new Repository { Get = (_, _) => Task.FromResult<IReadOnlyList<Character>>([fresh]) };
            var cache = new JsonCharacterCache(directory);
            var characters = new CharacterService(repository);
            var loading = new CharacterLoadingService(characters, repository, cache);

            await loading.SelectGameAsync(GameId.Poe1);
            Assert.Equal(fresh, Assert.Single(characters.Characters));
            Assert.Equal(fresh, Assert.Single(await cache.LoadAsync(GameId.Poe1)));
            Assert.Equal(CharacterLoadingState.Fresh, loading.State);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task SwitchingGames_IgnoresCompletionOfObsoleteSave()
    {
        var oldSave = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var oldCharacter = CharacterFor(GameId.Poe1, "old");
        var newCharacter = CharacterFor(GameId.Poe2, "new");
        var repository = new Repository { Get = (game, _) => Task.FromResult<IReadOnlyList<Character>>(game == GameId.Poe1 ? [oldCharacter] : [newCharacter]) };
        var cache = new Cache { Save = (game, _, _) => game == GameId.Poe1 ? oldSave.Task : Task.CompletedTask };
        var characters = new CharacterService(repository);
        var loading = new CharacterLoadingService(characters, repository, cache);

        Task oldTask = loading.SelectGameAsync(GameId.Poe1);
        await loading.SelectGameAsync(GameId.Poe2);
        oldSave.SetException(new IOException("obsolete save failed"));
        await oldTask;
        Assert.Equal(newCharacter, Assert.Single(characters.Characters));
        Assert.Equal(CharacterLoadingState.Fresh, loading.State);
        Assert.Contains("Poe2", loading.StatusMessage);
    }
}
