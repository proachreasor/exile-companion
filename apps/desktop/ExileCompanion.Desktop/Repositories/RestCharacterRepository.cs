
using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.tools.serialization;
using System.Net.Http;
using System.Net.Http.Json;

namespace ExileCompanion.Desktop.Repositories;

public sealed class RestCharacterRepository : ICharacterRepository
{
    private readonly HttpClient _httpClient;

    public RestCharacterRepository(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }


    public async Task<IReadOnlyList<Character>> GetCharactersAsync(
    GameId gameId,
    CancellationToken cancellationToken = default)
    {
        string gameIdString = gameId switch
        {
            GameId.Poe1 => "poe1",
            GameId.Poe2 => "poe2",
            _ => throw new ArgumentOutOfRangeException(nameof(gameId))
        };

        string requestUrl = $"api/games/{gameIdString}/characters";

        using HttpResponseMessage response =
            await _httpClient.GetAsync(requestUrl, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Failed to retrieve characters for {gameId}.",
                null,
                response.StatusCode);
        }

        var characters =
            await response.Content.ReadFromJsonAsync<List<Character>>(
                CharacterJsonOptions.Default,
                cancellationToken);

        return characters ?? new List<Character>();
    }

}
