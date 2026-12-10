
using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.tools.serialization;
using System.IO;
using System.Text.Json;

namespace ExileCompanion.Desktop.Services;

public sealed class JsonCharacterCache(string? cacheDirectory = null) : ICharacterCache
{
    private readonly string _cacheDirectory = cacheDirectory ?? Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
        "ExileCompanion",
        "Cache");
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public async Task<IReadOnlyList<Character>> LoadAsync(
        GameId gameId,
        CancellationToken cancellationToken = default)
    {
        string filePath = GetCachePath(gameId);
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(filePath))
            return [];

        var json = await File.ReadAllTextAsync(filePath, cancellationToken);
        var characters = JsonSerializer.Deserialize<IReadOnlyList<Character>>(json, CharacterJsonOptions.Default)
            ?? throw new InvalidDataException(
                "Character cache cannot contain a null JSON value.");
        return characters;
    }

    public async Task SaveAsync(
        GameId gameId,
        IReadOnlyList<Character> characters,
        CancellationToken cancellationToken = default)
    {
        string filePath = GetCachePath(gameId);
        await _saveLock.WaitAsync(cancellationToken);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            Directory.CreateDirectory(_cacheDirectory);
            string json = JsonSerializer.Serialize(characters, CharacterJsonOptions.Default);
            string tempPath = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            bool tempCreated = false;

            try
            {
                await using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true))
                {
                    tempCreated = true;
                    await using var writer = new StreamWriter(stream);
                    await writer.WriteAsync(json.AsMemory(), cancellationToken);
                    await writer.FlushAsync(cancellationToken);
                }

                cancellationToken.ThrowIfCancellationRequested();
                File.Move(tempPath, filePath, overwrite: true);
            }
            finally
            {
                if (tempCreated && File.Exists(tempPath))
                    File.Delete(tempPath);
            }
        }
        finally
        {
            _saveLock.Release();
        }
    }

    private string GetCachePath(GameId gameId)
    {
        return gameId switch
        {
            GameId.Poe1 => Path.Combine(_cacheDirectory, "poe1-characters.json"),
            GameId.Poe2 => Path.Combine(_cacheDirectory, "poe2-characters.json"),
            _ => throw new ArgumentOutOfRangeException(nameof(gameId))
        };
    }
}
