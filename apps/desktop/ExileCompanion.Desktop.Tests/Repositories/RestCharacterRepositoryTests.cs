
using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Repositories;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ExileCompanion.Desktop.Tests.Repositories;

public class RestCharacterRepositoryTests
{
    [Fact]
    public async Task GetCharactersAsync_ReturnsCharactersFromApi()
    {
        var handler = new FakeHttpMessageHandler
        {
            ResponseBody = """
            [
                {
                    "id": "poe1-1",
                    "name": "TestMarauder",
                    "gameId": "poe1",
                    "characterClass": "Marauder",
                    "level": 50,
                    "league": "Standard"
                }
            ]
            """
        };

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:3000/")
        };

        var repository = new RestCharacterRepository(httpClient);

        // TODO:
        // 1. Load GameId.Poe1 characters.
        var characters = await repository.GetCharactersAsync(GameId.Poe1);
        // 2. Assert one character is returned.
        Assert.Single(characters);
        // 3. Verify its Name and GameId.
        Assert.Equal("TestMarauder", characters[0].Name);
        Assert.Equal(GameId.Poe1, characters[0].GameId);
        // 4. Verify the requested URL is correct.
        Assert.Equal(new Uri("http://localhost:3000/api/games/poe1/characters"), handler.RequestedUri);
    }


    [Fact]
    public async Task GetCharactersAsync_ThrowsOnHttpError()
    {
        var handler = new FakeHttpMessageHandler
        {
            StatusCode = HttpStatusCode.InternalServerError,
            ResponseBody = """{"error":"Server unavailable"}"""
        };

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:3000/")
        };

        var repository = new RestCharacterRepository(httpClient);

        // TODO:
        // 1. Call GetCharactersAsync(GameId.Poe1).
        // 2. Assert that HttpRequestException is thrown.
        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => repository.GetCharactersAsync(GameId.Poe1));
        // 3. Verify that the exception's StatusCode is 500.
        Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
    }

    [Fact]
    public async Task GetCharactersAsync_ThrowsOnMalformedJson()
    {
        var handler = new FakeHttpMessageHandler
        {
            StatusCode = HttpStatusCode.OK,
            ResponseBody = "{ invalid json }"
        };

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:3000/")
        };

        var repository = new RestCharacterRepository(httpClient);

        // TODO:
        // 1. Call GetCharactersAsync(GameId.Poe1).
        // 2. Assert that JsonException is thrown.
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => repository.GetCharactersAsync(GameId.Poe1));
    }


    [Fact]
    public async Task GetCharactersAsync_CancelsRequestDuringHttpCall()
    {
        var handler = new FakeHttpMessageHandler
        {
            RequestStarted = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously),

            AllowResponse = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously)
        };

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost:3000/")
        };

        var repository = new RestCharacterRepository(httpClient);

        using var cancellation = new CancellationTokenSource();

        Task<IReadOnlyList<Character>> requestTask =
            repository.GetCharactersAsync(GameId.Poe1, cancellation.Token);

        await handler.RequestStarted.Task;

        // TODO:
        // 1. Cancel the request.
        cancellation.Cancel();
        // 2. Assert requestTask throws OperationCanceledException.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => requestTask);
        // 3. Verify the requested URL is the PoE1 endpoint.
        Assert.Equal(new Uri("http://localhost:3000/api/games/poe1/characters"), handler.RequestedUri);
    }


}
