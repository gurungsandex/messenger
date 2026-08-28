using System.Net;
using System.Net.Http;

namespace Messenger.Client.Core.Tests;

/// <summary>
/// A minimal <see cref="HttpMessageHandler"/> test double that records every request it sees
/// and answers with a caller-supplied response, keyed by a simple request-path match. Used to
/// verify <see cref="ApiClient"/> attaches the right headers without making a real network
/// call.
/// </summary>
internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    public List<HttpRequestMessage> Requests { get; } = new();

    public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        _responder = responder;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Clone the headers now -- the request object gets disposed by HttpClient right
        // after this returns, so capturing a reference to it isn't enough.
        var snapshot = new HttpRequestMessage(request.Method, request.RequestUri);
        foreach (var header in request.Headers)
            snapshot.Headers.TryAddWithoutValidation(header.Key, header.Value);
        Requests.Add(snapshot);

        return Task.FromResult(_responder(request));
    }

    public static HttpResponseMessage Json(HttpStatusCode status, string json) => new(status)
    {
        Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
    };
}
