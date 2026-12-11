using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Services;
using ExileCompanion.Desktop.Tests.Repositories;
using ExileCompanion.Desktop.ViewModels;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace ExileCompanion.Desktop.Tests.ViewModels;

public class PassiveTreeViewModelTests
{
    private const string Export = """{ "nodes": { "1": { "name": "Power", "x": 1, "y": 2, "out": [] } } }""";

    [Fact]
    public async Task ShowGameAsync_LoadsPoe2AndHidesItForPoe1()
    {
        var handler = new FakeHttpMessageHandler { ResponseBody = Export };
        using var client = new HttpClient(handler);
        var vm = new PassiveTreeViewModel(new PassiveTreeService(client));
        await vm.ShowGameAsync(GameId.Poe1);
        Assert.Null(handler.RequestedUri);
        await vm.ShowGameAsync(GameId.Poe2);
        Assert.True(vm.IsPoe2);
        Assert.Equal("Power", Assert.Single(vm.Tree!.Nodes).Name);
        await vm.ShowGameAsync(GameId.Poe1);
        Assert.False(vm.IsPoe2);
        Assert.Contains("not available", vm.Status);
    }

    [Fact]
    public async Task Refresh_FailureKeepsLoadedTreeAndReportsError()
    {
        var handler = new FakeHttpMessageHandler { ResponseBody = Export };
        using var client = new HttpClient(handler);
        var vm = new PassiveTreeViewModel(new PassiveTreeService(client));
        await vm.ShowGameAsync(GameId.Poe2);
        var original = vm.Tree;
        handler.StatusCode = HttpStatusCode.ServiceUnavailable;
        await vm.RefreshCommand.ExecuteAsync(null);
        Assert.Same(original, vm.Tree);
        Assert.Contains("Could not load", vm.Error);
        Assert.Contains("previously loaded", vm.Status);
        Assert.False(vm.IsLoading);
    }

    [Fact]
    public async Task InvalidExport_ShowsErrorInsteadOfCrashing()
    {
        using var client = new HttpClient(new FakeHttpMessageHandler { ResponseBody = "{}" });
        var vm = new PassiveTreeViewModel(new PassiveTreeService(client));
        await vm.ShowGameAsync(GameId.Poe2);
        Assert.Null(vm.Tree);
        Assert.Contains("contains no nodes", vm.Error);
        Assert.False(vm.IsLoading);
    }

    [Fact]
    public async Task SwitchingGamesDuringLoad_DoesNotReplacePoe1Status()
    {
        var handler = new FakeHttpMessageHandler
        {
            ResponseBody = Export,
            RequestStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously),
            AllowResponse = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously)
        };
        using var client = new HttpClient(handler);
        var vm = new PassiveTreeViewModel(new PassiveTreeService(client));
        Task loading = vm.ShowGameAsync(GameId.Poe2);
        await handler.RequestStarted.Task;
        await vm.ShowGameAsync(GameId.Poe1);
        handler.AllowResponse.SetResult(true);
        await loading;
        Assert.False(vm.IsPoe2);
        Assert.Contains("not available", vm.Status);
        Assert.NotNull(vm.Tree);
    }
}
