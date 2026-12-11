
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ExileCompanion.Desktop.Tests.Repositories;

public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;

    public string ResponseBody { get; set; } = "[]";

    public Uri? RequestedUri { get; private set; }
    public TaskCompletionSource<bool>? RequestStarted { get; set; }
    public TaskCompletionSource<bool>? AllowResponse { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(
    HttpRequestMessage request,
    CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        RequestedUri = request.RequestUri;

        RequestStarted?.TrySetResult(true);

        if (AllowResponse is not null)
        {
            await AllowResponse.Task.WaitAsync(cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();

        return new HttpResponseMessage(StatusCode)
        {
            Content = new StringContent(ResponseBody)
        };
    }
}
