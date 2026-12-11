using ExileCompanion.Desktop.Services;
using System.IO;
using System.Text.Json;

namespace ExileCompanion.Desktop.Tests.Services;

public class Poe2CharacterDetailMapperTests
{
    [Fact]
    public void Map_MapsEquipmentSkillsAndPassiveHashes()
    {
        const string json = """
        { "character": {
          "id": "sample", "experience": 123456,
          "equipment": [{ "name": "Storm", "typeLine": "Wand", "inventoryId": "Weapon", "rarity": "Rare", "explicitMods": [{ "description": "+10 Mana", "flags": { "crafted": true } }] }],
          "skills": [{ "name": "", "typeLine": "Spark", "socketedItems": [{ "name": "", "typeLine": "Arcane Tempo" }] }],
          "passives": { "hashes": [123, 456] }
        } }
        """;
        var (id, details) = Poe2CharacterDetailMapper.Map(json, isSample: true);

        Assert.Equal("sample", id);
        Assert.True(details.IsSample);
        Assert.Equal(123456, details.Experience);
        var item = Assert.Single(details.Equipment!);
        Assert.Equal("Storm (Wand)", item.DisplayName);
        Assert.Equal("Weapon", item.InventoryId);
        Assert.Equal("Rare", item.Rarity);
        Assert.Equal("+10 Mana", Assert.Single(item.ExplicitMods!));
        var skill = Assert.Single(details.Skills!);
        Assert.Equal("Spark", skill.DisplayName);
        Assert.Equal("Arcane Tempo", Assert.Single(skill.SocketedItems!).DisplayName);
        Assert.Equal(new uint[] { 123, 456 }, details.PassiveHashes);
    }

    [Fact]
    public void Map_PreservesUnavailableAndEmptyCollections()
    {
        var (_, details) = Poe2CharacterDetailMapper.Map("""{"character":{"id":"a","equipment":[],"skills":null,"passives":{}}}""", false);
        Assert.False(details.IsSample);
        Assert.Null(details.Experience);
        Assert.Empty(details.Equipment!);
        Assert.Null(details.Skills);
        Assert.Null(details.PassiveHashes);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"character\":{}}")]
    [InlineData("{\"character\":{\"id\":\"a\",\"experience\":-1}}")]
    [InlineData("{\"character\":{\"id\":\"a\",\"equipment\":[{\"name\":\"\"}]}}")]
    [InlineData("{\"character\":{\"id\":\"a\",\"skills\":[{\"name\":\"\",\"typeLine\":\"Gem\",\"explicitMods\":[{}]}]}}")]
    public void Map_RejectsInvalidDetails(string json)
    {
        Assert.Throws<InvalidDataException>(() => Poe2CharacterDetailMapper.Map(json, true));
    }

    [Fact]
    public void Map_RejectsMalformedJson()
    {
        Assert.Throws<JsonException>(() => Poe2CharacterDetailMapper.Map("{", true));
    }
}
