using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Repositories;
using ExileCompanion.Desktop.Services;
using System;
using System.IO;
using System.Threading.Tasks;

namespace ExileCompanion.Desktop.Tests.Repositories;

public class SampleCharacterDetailsTests
{
    [Fact]
    public async Task BundledFixtures_EnrichOnlyPoe2AndRoundTripThroughCache()
    {
        var repository = new LocalCharacterRepository(
            Path.Combine(AppContext.BaseDirectory, "character-fixtures.json"),
            Path.Combine(AppContext.BaseDirectory, "poe2-character-details.json"));
        var poe1 = await repository.GetCharactersAsync(GameId.Poe1);
        var poe2 = await repository.GetCharactersAsync(GameId.Poe2);
        Assert.All(poe1, character => Assert.Null(character.Details));
        Assert.Equal(2, poe2.Count);
        Assert.All(poe2, character => Assert.True(character.Details!.IsSample));
        var sorceress = Assert.Single(poe2, character => character.Id == "poe2-sorceress-01");
        Assert.Equal(2, sorceress.Details!.Equipment!.Count);
        Assert.Equal("Frostbolt", Assert.Single(sorceress.Details.Skills!).TypeLine);
        Assert.Equal(3, sorceress.Details.PassiveHashes!.Count);

        string directory = Path.Combine(Path.GetTempPath(), "ExileCompanionTests", Guid.NewGuid().ToString());
        try
        {
            var cache = new JsonCharacterCache(directory);
            await cache.SaveAsync(GameId.Poe2, poe2);
            var loaded = await cache.LoadAsync(GameId.Poe2);
            var saved = Assert.Single(loaded, character => character.Id == sorceress.Id);
            Assert.True(saved.Details!.IsSample);
            Assert.Equal("Glacial Branch", saved.Details.Equipment![0].Name);
            Assert.Equal("Arcane Tempo", saved.Details.Skills![0].SocketedItems![1].TypeLine);
            Assert.Equal(new uint[] { 10001, 10002, 10003 }, saved.Details.PassiveHashes);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("[{\"character\":{\"id\":\"unknown\"}}]")]
    [InlineData("[{\"character\":{\"id\":\"poe2-sorceress-01\"}},{\"character\":{\"id\":\"poe2-sorceress-01\"}}]")]
    public async Task InvalidFixtureLinks_AreReported(string detailsJson)
    {
        string directory = Path.Combine(Path.GetTempPath(), "ExileCompanionTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(directory);
        string detailsPath = Path.Combine(directory, "details.json");
        try
        {
            await File.WriteAllTextAsync(detailsPath, detailsJson);
            var repository = new LocalCharacterRepository(Path.Combine(AppContext.BaseDirectory, "character-fixtures.json"), detailsPath);
            await Assert.ThrowsAsync<InvalidDataException>(() => repository.GetCharactersAsync(GameId.Poe2));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
