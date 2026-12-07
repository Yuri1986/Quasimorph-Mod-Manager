using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Exceptions;
using QMM.Core.Http.Models;

namespace QMM.Core.Http.Services;

/// <summary>
/// <see cref="IHttpRequestTimeout" /> with a <see cref="CancellationTokenSource" /> timed by <see cref="TimeProvider" />,
/// linked to the caller's token. The client's own timeout is switched off, so HttpClient's 100 s default can't blur a
/// timeout and a cancellation together.
/// </summary>
public sealed class HttpRequestTimeout : IHttpRequestTimeout
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TimeProvider _time;

    public HttpRequestTimeout(IHttpClientFactory httpClientFactory, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(httpClientFactory);
        ArgumentNullException.ThrowIfNull(time);
        _httpClientFactory = httpClientFactory;
        _time = time;
    }

    /// <inheritdoc />
    public async Task<T> RunAsync<T>(
        TimeSpan timeout,
        Func<HttpClient, CancellationToken, Task<T>> request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        using var timeoutSource = new CancellationTokenSource(timeout, _time);
        using var linkedSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
        try
        {
            using var client = _httpClientFactory.CreateClient(HttpClientNames.Default);
            client.Timeout = Timeout.InfiniteTimeSpan;
            return await request(client, linkedSource.Token).ConfigureAwait(false);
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