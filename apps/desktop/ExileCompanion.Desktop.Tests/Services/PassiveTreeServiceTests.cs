using ExileCompanion.Desktop.Tests.Repositories;
using ExileCompanion.Desktop.Services;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace ExileCompanion.Desktop.Tests.Services;

public class PassiveTreeServiceTests
{
    private const string Export = """
        { "nodes": {
          "0": { "out": ["1"] },
          "1": { "name": "Power", "x": 12.5, "y": -20, "isNotable": true, "stats": ["+5 Strength"], "out": ["2"] },
          "2": { "name": "", "x": 100, "y": 5, "out": ["1"] }
        } }
        """;

    [Fact]
    public async Task LoadAsync_MapsNodesAndDeduplicatesConnections()
    {
        var handler = new FakeHttpMessageHandler { ResponseBody = Export };
        using var client = new HttpClient(handler);
        var tree = await new PassiveTreeService(client).LoadAsync();

        Assert.Equal(new Uri(PassiveTreeService.ExportUrl), handler.RequestedUri);
        Assert.Equal(2, tree.Nodes.Count);
        Assert.Equal("Power", tree.Nodes[0].Name);
        Assert.Equal(12.5, tree.Nodes[0].X);
        Assert.Equal(-20, tree.Nodes[0].Y);
        Assert.True(tree.Nodes[0].IsNotable);
        Assert.Equal("+5 Strength", Assert.Single(tree.Nodes[0].Stats));
        Assert.Equal("Unnamed connector", tree.Nodes[1].Name);
        var connection = Assert.Single(tree.Connections);
        Assert.Equal("1", connection.From.Id);
        Assert.Equal("2", connection.To.Id);
    }

    [Fact]
    public async Task LoadAsync_PreservesAscendancyClustersAndSeparatesTheirVisualConnections()
    {
        const string json = """
            { "nodes": {
              "main": { "name": "Class", "x": 0, "y": 0, "out": ["main2", "start"] },
              "main2": { "name": "Passive", "x": 10, "y": 20, "out": [] },
              "start": { "name": "Titan", "ascendancyId": "Warrior1", "x": 100, "y": 200, "out": ["small", "other", "main"] },
              "small": { "name": "Armour", "ascendancyId": "Warrior1", "x": 110, "y": 210, "out": ["start"] },
              "other": { "name": "Brute", "ascendancyId": "Warrior2", "x": 200, "y": 300, "out": [] }
            } }
            """;
        using var client = new HttpClient(new FakeHttpMessageHandler { ResponseBody = json });

        var tree = await new PassiveTreeService(client).LoadAsync();

        Assert.Equal(5, tree.Nodes.Count);
        var start = Assert.Single(tree.Nodes, node => node.Id == "start");
        Assert.Equal("Warrior1", start.AscendancyId);
        Assert.Equal(100, start.X);
        Assert.Equal(200, start.Y);
        Assert.Equal(4, tree.Connections.Count);
        Assert.Equal(2, System.Linq.Enumerable.Count(tree.Connections, edge => edge.IsVisible));
        Assert.Contains(tree.Connections, edge => edge.From.Id == "main" && edge.To.Id == "main2" && edge.IsVisible);
        Assert.Contains(tree.Connections, edge => edge.From.Id == "start" && edge.To.Id == "small" && edge.IsVisible);
        Assert.Contains(tree.Connections, edge => edge.From.Id == "main" && edge.To.Id == "start" && !edge.IsVisible);
        Assert.Contains(tree.Connections, edge => edge.From.Id == "start" && edge.To.Id == "other" && !edge.IsVisible);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"nodes\": {\"1\": {\"name\": \"Bad\", \"x\": 1}}}")]
    [InlineData("{\"nodes\": {\"1\": {\"name\": \"Bad\", \"x\": 1, \"y\": 2, \"out\": [\"missing\"]}}}")]
    public async Task LoadAsync_RejectsInvalidExport(string json)
    {
        using var client = new HttpClient(new FakeHttpMessageHandler { ResponseBody = json });
        await Assert.ThrowsAsync<InvalidDataException>(() => new PassiveTreeService(client).LoadAsync());
    }

    [Fact]
    public async Task LoadAsync_PropagatesHttpFailure()
    {
        using var client = new HttpClient(new FakeHttpMessageHandler { StatusCode = HttpStatusCode.ServiceUnavailable });
        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => new PassiveTreeService(client).LoadAsync());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, exception.StatusCode);
    }
}
