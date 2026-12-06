using QMM.Core.Http.Exceptions;

namespace QMM.Core.Http.Abstractions;

/// <summary>
/// Runs one HTTP request (with whatever reading of the answer belongs to it) on a fresh client of the named
/// <see cref="IHttpClientFactory" /> client, with a per-request timeout that replaces <see cref="HttpClient.Timeout" />.
/// </summary>
public interface IHttpRequestTimeout
{
    /// <summary>
    /// Runs <paramref name="request" /> with a client and a token that is cancelled after <paramref name="timeout" />
    /// (<see cref="Timeout.InfiniteTimeSpan" /> for none) or when <paramref name="cancellationToken" /> is.
    /// </summary>
    /// <exception cref="HttpRequestTimedOutException">The timeout ran out before the request finished.</exception>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    Task<T> RunAsync<T>(
        TimeSpan timeout,
        Func<HttpClient, CancellationToken, Task<T>> request,
        CancellationToken cancellationToken);

    /// <inheritdoc cref="RunAsync{T}" />
    Task RunAsync(
        TimeSpan timeout,
        Func<HttpClient, CancellationToken, Task> request,
        CancellationToken cancellationToken);
}