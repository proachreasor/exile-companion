
using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Services;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ExileCompanion.Desktop.Tests.Services;

public class JsonCharacterCacheTests
{
    [Fact]
    public async Task SaveAndLoad_PreservesCharacters()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "ExileCompanionTests",
            Guid.NewGuid().ToString());

        try
        {
            var cache = new JsonCharacterCache(directory);

            var character = new Character(
                "poe1-1",
                "TestMarauder",
                GameId.Poe1,
                "Marauder",
                50,
                "Standard");

            // TODO:
            // 1. Save the character under GameId.Poe1.
            await cache.SaveAsync(GameId.Poe1, [character]);
            // 2. Load the characters for GameId.Poe1.
            var loadedCharacters = await cache.LoadAsync(GameId.Poe1);
            // 3. Assert exactly one character was loaded.
            Assert.Single(loadedCharacters);
            // 4. Assert the loaded character matches the original.
            Assert.Equal(character, loadedCharacters[0]);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task LoadAsync_ReturnsEmptyWhenCacheIsMissing()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "ExileCompanionTests",
            Guid.NewGuid().ToString());

        var cache = new JsonCharacterCache(directory);

        // TODO:
        // 1. Load GameId.Poe1.
        var loadedCharacters = await cache.LoadAsync(GameId.Poe1);
        // 2. Assert the returned collection is empty.
        Assert.Empty(loadedCharacters);
    }

    [Fact]
    public async Task LoadAsync_ThrowsForMalformedJson()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "ExileCompanionTests",
            Guid.NewGuid().ToString());

        try
        {
            Directory.CreateDirectory(directory);

            string filePath = Path.Combine(
                directory,
                "poe1-characters.json");

            await File.WriteAllTextAsync(
                filePath,
                "{ invalid json }");

            var cache = new JsonCharacterCache(directory);

            // TODO:
            // 1. Attempt to load GameId.Poe1.
            // 2. Assert that JsonException is thrown.
            await Assert.ThrowsAsync<JsonException>(() => cache.LoadAsync(GameId.Poe1));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }


    [Fact]
    public async Task SaveAndLoad_KeepsGameCachesSeparate()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "ExileCompanionTests",
            Guid.NewGuid().ToString());

        try
        {
            var cache = new JsonCharacterCache(directory);

            var poe1Character = new Character(
                "poe1-1", "TestMarauder",
                GameId.Poe1, "Marauder", 50, "Standard");

            var poe2Character = new Character(
                "poe2-1", "TestWarrior",
                GameId.Poe2, "Warrior", 40, "Standard");

            // TODO:
            // 1. Save poe1Character under GameId.Poe1.
            await cache.SaveAsync(GameId.Poe1, [poe1Character]);
            // 2. Save poe2Character under GameId.Poe2.
            await cache.SaveAsync(GameId.Poe2, [poe2Character]);
            // 3. Load both game caches separately.
            var loadedPoe1Characters = await cache.LoadAsync(GameId.Poe1);
            var loadedPoe2Characters = await cache.LoadAsync(GameId.Poe2);
            // 4. Verify each contains only its expected character.
            Assert.Single(loadedPoe1Characters);
            Assert.Equal(poe1Character, loadedPoe1Characters[0]);
            Assert.Single(loadedPoe2Characters);
            Assert.Equal(poe2Character, loadedPoe2Characters[0]);

        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task SaveAsync_ReplacesExistingFileAndCleansUpTemporaryFiles()
    {
        string directory = CreateTestDirectoryPath();
        var cache = new JsonCharacterCache(directory);
        var original = CreateCharacter("original");
        var replacement = CreateCharacter("replacement");

        try
        {
            await cache.SaveAsync(GameId.Poe1, [original]);
            await cache.SaveAsync(GameId.Poe1, [replacement]);

            Assert.Equal(replacement, Assert.Single(await cache.LoadAsync(GameId.Poe1)));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    [Fact]
    public async Task SaveAsync_AlreadyCancelledDoesNotChangeExistingCache()
    {
        string directory = CreateTestDirectoryPath();
        var cache = new JsonCharacterCache(directory);
        var original = CreateCharacter("original");
        using var cancellation = new CancellationTokenSource();

        try
        {
            await cache.SaveAsync(GameId.Poe1, [original]);
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => cache.SaveAsync(GameId.Poe1, [CreateCharacter("replacement")], cancellation.Token));

            Assert.Equal(original, Assert.Single(await cache.LoadAsync(GameId.Poe1)));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    [Fact]
    public async Task LoadAsync_AlreadyCancelledThrowsEvenWhenCacheIsMissing()
    {
        var cache = new JsonCharacterCache(CreateTestDirectoryPath());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => cache.LoadAsync(GameId.Poe1, cancellation.Token));
    }

    [Fact]
    public async Task SaveAsync_CancellationDuringSerializationPreservesExistingCache()
    {
        string directory = CreateTestDirectoryPath();
        var cache = new JsonCharacterCache(directory);
        var original = CreateCharacter("original");
        using var cancellation = new CancellationTokenSource();

        try
        {
            await cache.SaveAsync(GameId.Poe1, [original]);
            var characters = new CallbackCharacters(CreateCharacter("replacement"), cancellation.Cancel);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => cache.SaveAsync(GameId.Poe1, characters, cancellation.Token));

            Assert.Equal(original, Assert.Single(await cache.LoadAsync(GameId.Poe1)));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    [Fact]
    public async Task SaveAsync_SerializationFailurePreservesExistingCache()
    {
        string directory = CreateTestDirectoryPath();
        var cache = new JsonCharacterCache(directory);
        var original = CreateCharacter("original");

        try
        {
            await cache.SaveAsync(GameId.Poe1, [original]);
            string filePath = Path.Combine(directory, "poe1-characters.json");
            string originalJson = await File.ReadAllTextAsync(filePath);
            var characters = new CallbackCharacters(original, () => throw new InvalidOperationException("Serialization failed."));

            await Assert.ThrowsAsync<InvalidOperationException>(() => cache.SaveAsync(GameId.Poe1, characters));

            Assert.Equal(originalJson, await File.ReadAllTextAsync(filePath));
            Assert.Equal(original, Assert.Single(await cache.LoadAsync(GameId.Poe1)));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    [Fact]
    public async Task SaveAsync_CommitFailureCleansUpTemporaryFileAndReleasesLock()
    {
        string directory = CreateTestDirectoryPath();
        var cache = new JsonCharacterCache(directory);
        string destination = Path.Combine(directory, "poe1-characters.json");
        var character = CreateCharacter("test");

        try
        {
            Directory.CreateDirectory(destination);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => cache.SaveAsync(GameId.Poe1, [character]));
            Assert.True(Directory.Exists(destination));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));

            Directory.Delete(destination);
            await cache.SaveAsync(GameId.Poe1, [character]);
            Assert.Equal(character, Assert.Single(await cache.LoadAsync(GameId.Poe1)));
        }
        finally
        {
            DeleteTestDirectory(directory);
        }
    }

    [Fact]
    public async Task SaveAsync_CancelledWhileWaitingDoesNotInterruptActiveSave()
    {
        string directory = CreateTestDirectoryPath();
        var cache = new JsonCharacterCache(directory);
        var original = CreateCharacter("first");
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        using var cancellation = new CancellationTokenSource();
        var blockedCharacters = new CallbackCharacters(original, () =>
        {
            started.TrySetResult(true);
            if (!release.Wait(TimeSpan.FromSeconds(10)))
                throw new TimeoutException("Timed out waiting to release the save.");
        });
        Task firstSave = Task.Run(() => cache.SaveAsync(GameId.Poe1, blockedCharacters));

        try
        {
            await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Task waitingSave = cache.SaveAsync(GameId.Poe1, [CreateCharacter("cancelled")], cancellation.Token);
            Assert.False(waitingSave.IsCompleted);
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waitingSave);

            var next = CreateCharacter("next");
            Task nextSave = cache.SaveAsync(GameId.Poe1, [next]);
            Assert.False(nextSave.IsCompleted);
            release.Set();
            await Task.WhenAll(firstSave, nextSave);
            Assert.Equal(next, Assert.Single(await cache.LoadAsync(GameId.Poe1)));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            release.Set();
            try
            {
                await firstSave;
            }
            finally
            {
                DeleteTestDirectory(directory);
            }
        }
    }

    [Fact]
    public async Task SaveAsync_SeparateInstancesCanWriteSameCacheConcurrently()
    {
        string directory = CreateTestDirectoryPath();
        var firstCache = new JsonCharacterCache(directory);
        var secondCache = new JsonCharacterCache(directory);
        var first = CreateCharacter("first");
        var second = CreateCharacter("second");
        var firstStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();

        void Block(TaskCompletionSource<bool> started)
        {
            started.TrySetResult(true);
            if (!release.Wait(TimeSpan.FromSeconds(10)))
                throw new TimeoutException("Timed out waiting to release the saves.");
        }

        Task firstSave = Task.Run(() => firstCache.SaveAsync(GameId.Poe1, new CallbackCharacters(first, () => Block(firstStarted))));
        Task secondSave = Task.Run(() => secondCache.SaveAsync(GameId.Poe1, new CallbackCharacters(second, () => Block(secondStarted))));

        try
        {
            await Task.WhenAll(firstStarted.Task, secondStarted.Task).WaitAsync(TimeSpan.FromSeconds(10));
            release.Set();
            await Task.WhenAll(firstSave, secondSave);

            var saved = Assert.Single(await firstCache.LoadAsync(GameId.Poe1));
            Assert.Contains(saved, (IEnumerable<Character>)[first, second]);
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            release.Set();
            try
            {
                await Task.WhenAll(firstSave, secondSave);
            }
            finally
            {
                DeleteTestDirectory(directory);
            }
        }
    }

    private static string CreateTestDirectoryPath() => Path.Combine(
        Path.GetTempPath(), "ExileCompanionTests", Guid.NewGuid().ToString());

    private static void DeleteTestDirectory(string directory)
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }

    private static Character CreateCharacter(string id) => new(
        id, "TestMarauder", GameId.Poe1, "Marauder", 50, "Standard");

    private sealed class CallbackCharacters(Character character, Action onEnumerate) : IReadOnlyList<Character>
    {
        private readonly Character _character = character;
        private readonly Action _onEnumerate = onEnumerate;

        public int Count => 1;
        public Character this[int index] => index == 0 ? _character : throw new ArgumentOutOfRangeException(nameof(index));

        public IEnumerator<Character> GetEnumerator()
        {
            _onEnumerate();
            return ((IEnumerable<Character>)[_character]).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
