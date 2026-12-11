namespace ExileCompanion.Desktop.Models;

public sealed record PassiveNode(string Id, string Name, double X, double Y, bool IsNotable, bool IsKeystone, bool IsJewelSocket, IReadOnlyList<string> Stats, string? AscendancyId = null);

public sealed record PassiveConnection(PassiveNode From, PassiveNode To)
{
    // Class-to-ascendancy links in the export describe membership, not paths on the tree.
    public bool IsVisible => string.Equals(From.AscendancyId, To.AscendancyId, StringComparison.Ordinal);
}

public sealed record PassiveTree(IReadOnlyList<PassiveNode> Nodes, IReadOnlyList<PassiveConnection> Connections);
