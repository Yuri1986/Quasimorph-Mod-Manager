using System.Net;

namespace QMM.Tests.Common.Http.Services;

/// <summary>
/// <see cref="HttpMessageHandler" /> that answers from a function supplied by the test and records every request
/// and its body. Nothing goes to the network.
/// </summary>
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly List<HttpRequestMessage> _requests = [];
    private readonly List<string?> _bodies = [];

    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _respond;

    public StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
    {
        _respond = respond;
    }

    /// <summary>
    /// Answers every request with an empty <c>200 OK</c>.
    /// </summary>
    public StubHttpMessageHandler()
        : this(_ => new HttpResponseMessage(HttpStatusCode.OK))
    {
    }

    /// <summary>
    /// Answers synchronously from <paramref name="respond" />.
    /// </summary>
    public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
        : this((request, _) => Task.FromResult(respond(request)))
    {
    }

    /// <summary>
    /// Every request received so far, in order.
    /// </summary>
    public IReadOnlyList<HttpRequestMessage> Requests => _requests;

    /// <summary>
    /// The body of every request received so far (read before answering), in order; <c>null</c> without content.
    /// </summary>
    public IReadOnlyList<string?> Bodies => _bodies;

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _requests.Add(request);
        _bodies.Add(request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken));
        var response = await _respond(request, cancellationToken);
        response.RequestMessage ??= request;
        return response;
    }
}