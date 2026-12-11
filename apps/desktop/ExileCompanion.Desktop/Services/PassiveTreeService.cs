using ExileCompanion.Desktop.Models;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExileCompanion.Desktop.Services;

public sealed class PassiveTreeService(HttpClient client)
{
    public const string ExportUrl = "https://raw.githubusercontent.com/grindinggear/poe2-skilltree-export/main/data.json";

    public async Task<PassiveTree> LoadAsync(CancellationToken cancellationToken = default)
    {
        using var response = await client.GetAsync(ExportUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var export = await JsonSerializer.DeserializeAsync<Export>(stream, cancellationToken: cancellationToken)
            ?? throw new InvalidDataException("The passive tree export is empty.");
        if (export.Nodes is null || export.Nodes.Count == 0)
            throw new InvalidDataException("The passive tree export contains no nodes.");

        var nodes = new Dictionary<string, PassiveNode>();
        foreach (var (id, node) in export.Nodes)
        {
            // The export includes a virtual root without coordinates.
            if (node.X is null && node.Y is null && node.Name is null)
                continue;
            if (node.X is null || node.Y is null || !double.IsFinite(node.X.Value) || !double.IsFinite(node.Y.Value))
                throw new InvalidDataException($"Passive node {id} has invalid coordinates.");
            string name = string.IsNullOrWhiteSpace(node.Name) ? "Unnamed connector" : node.Name;
            string? ascendancyId = string.IsNullOrWhiteSpace(node.AscendancyId) ? null : node.AscendancyId;
            nodes.Add(id, new PassiveNode(id, name, node.X.Value, node.Y.Value, node.IsNotable, node.IsKeystone, node.IsJewelSocket, node.Stats ?? [], ascendancyId));
        }
        if (nodes.Count == 0)
            throw new InvalidDataException("The passive tree export contains no drawable nodes.");

        var connections = new List<PassiveConnection>();
        var seen = new HashSet<(string, string)>();
        foreach (var (id, node) in export.Nodes)
        {
            if (!nodes.TryGetValue(id, out var from))
                continue;
            foreach (string target in node.Out ?? [])
            {
                if (!nodes.TryGetValue(target, out var to))
                {
                    if (export.Nodes.TryGetValue(target, out var virtualNode) && virtualNode.X is null && virtualNode.Y is null && virtualNode.Name is null)
                        continue;
                    throw new InvalidDataException($"Passive node {id} refers to missing node {target}.");
                }
                var key = string.CompareOrdinal(id, target) < 0 ? (id, target) : (target, id);
                if (seen.Add(key))
                    connections.Add(new PassiveConnection(from, to));
            }
        }
        return new PassiveTree(nodes.Values.ToArray(), connections);
    }

    private sealed class Export
    {
        [JsonPropertyName("nodes")]
        public Dictionary<string, ExportNode>? Nodes { get; set; }
    }

    private sealed class ExportNode
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("x")] public double? X { get; set; }
        [JsonPropertyName("y")] public double? Y { get; set; }
        [JsonPropertyName("isNotable")] public bool IsNotable { get; set; }
        [JsonPropertyName("isKeystone")] public bool IsKeystone { get; set; }
        [JsonPropertyName("isJewelSocket")] public bool IsJewelSocket { get; set; }
        [JsonPropertyName("ascendancyId")] public string? AscendancyId { get; set; }
        [JsonPropertyName("stats")] public string[]? Stats { get; set; }
        [JsonPropertyName("out")] public string[]? Out { get; set; }
    }
}
