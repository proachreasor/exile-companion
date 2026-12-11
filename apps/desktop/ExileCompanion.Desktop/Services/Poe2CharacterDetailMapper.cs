using ExileCompanion.Desktop.Models;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExileCompanion.Desktop.Services;

/// <summary>Maps the supported subset of GGG's character-detail response to desktop models.</summary>
public static class Poe2CharacterDetailMapper
{
    public static (string Id, CharacterDetails Details) Map(string json, bool isSample)
    {
        var response = JsonSerializer.Deserialize<Response>(json)
            ?? throw new InvalidDataException("Character detail response is null.");
        var character = response.Character ?? throw new InvalidDataException("Character detail response has no character.");
        if (string.IsNullOrWhiteSpace(character.Id))
            throw new InvalidDataException("Character detail response has no character ID.");
        if (character.Experience < 0)
            throw new InvalidDataException("Character experience cannot be negative.");
        return (character.Id, new CharacterDetails(
            isSample,
            character.Experience,
            MapItems(character.Equipment),
            MapItems(character.Skills),
            character.Passives?.Hashes));
    }

    private static IReadOnlyList<CharacterItem>? MapItems(Item[]? items)
    {
        if (items is null)
            return null;
        return items.Select(item =>
        {
            if (item is null || item.Name is null || string.IsNullOrWhiteSpace(item.TypeLine))
                throw new InvalidDataException("A character item is missing its name or type line.");
            var mods = item.ExplicitMods?.Select(mod =>
            {
                if (mod is null || string.IsNullOrWhiteSpace(mod.Description))
                    throw new InvalidDataException("A character item has an invalid modifier.");
                return mod.Description;
            }).ToArray();
            return new CharacterItem(item.Name, item.TypeLine, item.InventoryId, item.Rarity, mods, MapItems(item.SocketedItems));
        }).ToArray();
    }

    private sealed class Response
    {
        [JsonPropertyName("character")] public Detail? Character { get; set; }
    }

    private sealed class Detail
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("experience")] public long? Experience { get; set; }
        [JsonPropertyName("equipment")] public Item[]? Equipment { get; set; }
        [JsonPropertyName("skills")] public Item[]? Skills { get; set; }
        [JsonPropertyName("passives")] public Passives? Passives { get; set; }
    }

    private sealed class Passives
    {
        [JsonPropertyName("hashes")] public uint[]? Hashes { get; set; }
    }

    private sealed class Item
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("typeLine")] public string? TypeLine { get; set; }
        [JsonPropertyName("inventoryId")] public string? InventoryId { get; set; }
        [JsonPropertyName("rarity")] public string? Rarity { get; set; }
        [JsonPropertyName("explicitMods")] public ItemMod[]? ExplicitMods { get; set; }
        [JsonPropertyName("socketedItems")] public Item[]? SocketedItems { get; set; }
    }

    private sealed class ItemMod
    {
        [JsonPropertyName("description")] public string? Description { get; set; }
    }
}
