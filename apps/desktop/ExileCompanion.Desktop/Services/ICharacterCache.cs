using ExileCompanion.Desktop.Models;

namespace ExileCompanion.Desktop.Services;

public interface ICharacterCache
{
    Task<IReadOnlyList<Character>> LoadAsync(
        GameId gameId,
        CancellationToken cancellationToken = default);

    Task SaveAsync(
        GameId gameId,
        IReadOnlyList<Character> characters,
        CancellationToken cancellationToken = default);
}