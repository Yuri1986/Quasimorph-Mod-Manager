using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Exceptions;
using QMM.Core.Http.Models;

namespace QMM.Core.Http.Services;

/// <summary>
/// <see cref="IHttpRequestTimeout" /> with a linked <see cref="CancellationTokenSource" />. The client's own timeout is
/// switched off, so HttpClient's 100 s default can't blur a timeout and a cancellation together.
/// </summary>
public sealed class HttpRequestTimeout : IHttpRequestTimeout
{
    private readonly IHttpClientFactory _httpClientFactory;

    public HttpRequestTimeout(IHttpClientFactory httpClientFactory)
    {
        ArgumentNullException.ThrowIfNull(httpClientFactory);
        _httpClientFactory = httpClientFactory;
    }

    /// <inheritdoc />
    public async Task<T> RunAsync<T>(
        TimeSpan timeout,
        Func<HttpClient, CancellationToken, Task<T>> request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        try
        {
            using var client = _httpClientFactory.CreateClient(HttpClientNames.Default);
            client.Timeout = Timeout.InfiniteTimeSpan;
            return await request(client, timeoutSource.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Also a cancellation the handler raised on its own: whatever the caller didn't cancel counts as a timeout.
            throw new HttpRequestTimedOutException(timeout, exception);
        }
    }

    /// <inheritdoc />
    public Task RunAsync(
        TimeSpan timeout,
        Func<HttpClient, CancellationToken, Task> request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return RunAsync(
            timeout,
            async (client, token) =>
            {
                await request(client, token).ConfigureAwait(false);
                return true;
            },
            cancellationToken);
    }
}