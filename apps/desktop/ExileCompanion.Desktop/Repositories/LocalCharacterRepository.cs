
using System.IO;
using System.Text.Json;
using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Services;
using ExileCompanion.Desktop.tools.serialization;

namespace ExileCompanion.Desktop.Repositories;

/// <summary>
/// Loads character data from a local JSON file.
/// </summary>
public sealed class LocalCharacterRepository : ICharacterRepository
{
    /// <summary>
    /// The path to the character data file.
    /// </summary>
    private readonly string _filePath;
    private readonly string? _poe2DetailsPath;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalCharacterRepository"/> class.
    /// </summary>
    /// <param name="filePath">The path to the JSON character file.</param>
    /// <param name="poe2DetailsPath">Optional path to synthetic PoE2 detail responses.</param>
    public LocalCharacterRepository(string filePath, string? poe2DetailsPath = null)
    {
        _filePath = filePath;
        _poe2DetailsPath = poe2DetailsPath;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Character>> GetCharactersAsync(
        GameId gameId,
        CancellationToken cancellationToken = default)
    {
        string json = await File.ReadAllTextAsync(_filePath,cancellationToken);

        // The file is keyed by the lowercase game name (for example "poe1"), so one file serves every game.
        var data = JsonSerializer.Deserialize<Dictionary<string, List<Character>>>(json, CharacterJsonOptions.Default);

        // A missing game or null list means "no characters" rather than an error;
        // a missing file or malformed JSON still throws above.
        if(data == null || !data.TryGetValue(gameId.ToString().ToLowerInvariant(), out var characters) ||
        characters == null)
        {
            return Array.Empty<Character>();
        }

        if (gameId != GameId.Poe2 || _poe2DetailsPath is null)
            return characters;

        string detailsJson = await File.ReadAllTextAsync(_poe2DetailsPath, cancellationToken);
        using var document = JsonDocument.Parse(detailsJson);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("PoE2 sample details must be an array.");

        var details = new Dictionary<string, CharacterDetails>(StringComparer.Ordinal);
        foreach (var response in document.RootElement.EnumerateArray())
        {
            var mapped = Poe2CharacterDetailMapper.Map(response.GetRawText(), isSample: true);
            if (!details.TryAdd(mapped.Id, mapped.Details))
                throw new InvalidDataException($"Duplicate PoE2 sample details for {mapped.Id}.");
        }
        if (details.Keys.Except(characters.Select(character => character.Id), StringComparer.Ordinal).Any())
            throw new InvalidDataException("PoE2 sample details do not match the character fixtures.");

        return characters.Select(character => details.TryGetValue(character.Id, out var detail)
            ? character with { Details = detail }
            : character).ToArray();
    }
}
