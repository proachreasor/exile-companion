namespace ExileCompanion.Desktop.Models;

/// <summary>Additional character data; null collections mean the source did not provide them.</summary>
public sealed record CharacterDetails(
    bool IsSample,
    long? Experience,
    IReadOnlyList<CharacterItem>? Equipment,
    IReadOnlyList<CharacterItem>? Skills,
    IReadOnlyList<uint>? PassiveHashes);

/// <summary>Item information shared by equipment and skill gems.</summary>
public sealed record CharacterItem(
    string Name,
    string TypeLine,
    string? InventoryId,
    string? Rarity,
    IReadOnlyList<string>? ExplicitMods,
    IReadOnlyList<CharacterItem>? SocketedItems)
{
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? TypeLine : $"{Name} ({TypeLine})";
}
