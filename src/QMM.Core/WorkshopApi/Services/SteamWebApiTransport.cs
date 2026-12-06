using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.Logging;

using QMM.Core.Http.Models;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.WorkshopApi.Services;

/// <summary>
/// Posts form data to the Steam Web API with a per-attempt timeout and one retry for network errors, timeouts,
/// HTTP 5xx and 429. Other failures are returned at once as a <see cref="WorkshopApiError" />.
/// </summary>
public sealed class SteamWebApiTransport : IWorkshopApiTransport
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly WorkshopApiOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<SteamWebApiTransport> _logger;

    public SteamWebApiTransport(
        IHttpClientFactory httpClientFactory,
        WorkshopApiOptions options,
        TimeProvider time,
        ILogger<SteamWebApiTransport> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClientFactory);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _httpClientFactory = httpClientFactory;
        _options = options;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<WorkshopApiResult<TResponse>> PostAsync<TResponse>(
        string path,
        IReadOnlyList<KeyValuePair<string, string>> form,
        CancellationToken cancellationToken)
        where TResponse : class
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(form);

        var uri = new Uri(_options.BaseAddress, path);
        var first = await SendOnceAsync<TResponse>(uri, form, cancellationToken).ConfigureAwait(false);
        if (first.Result.IsSuccess || !first.Retryable)
        {
            LogIfFailed(uri, first.Result);
            return first.Result;
        }

        _logger.LogWarning(
            "Steam Web API call to {Uri} failed ({Kind}: {Message}); retrying once",
            uri,
            first.Result.Error.Kind,
            first.Result.Error.Message);
        await Task.Delay(_options.RetryDelay, _time, cancellationToken).ConfigureAwait(false);

        var second = await SendOnceAsync<TResponse>(uri, form, cancellationToken).ConfigureAwait(false);
        LogIfFailed(uri, second.Result);
        return second.Result;
    }

    private async Task<Attempt<TResponse>> SendOnceAsync<TResponse>(
        Uri uri,
        IReadOnlyList<KeyValuePair<string, string>> form,
        CancellationToken cancellationToken)
        where TResponse : class
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.Timeout);

        try
        {
            using var client = _httpClientFactory.CreateClient(HttpClientNames.Default);
            // The per-attempt timeout above governs; HttpClient's own 100 s default would only blur the two apart.
            client.Timeout = System.Threading.Timeout.InfiniteTimeSpan;
            using var content = new FormUrlEncodedContent(form);
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("POST {Uri}", uri);
            }

            using var response = await client.PostAsync(uri, content, timeout.Token).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var status = response.StatusCode;
                var retryable = (int)status >= 500 || status == HttpStatusCode.TooManyRequests;
                return new(
                    new(new WorkshopApiError(
                        WorkshopApiErrorKind.HttpStatus,
                        $"Steam answered HTTP {(int)status} ({status}).",
                        status)),
                    retryable);
            }

            var stream = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            await using (stream.ConfigureAwait(false))
            {
                var value = await JsonSerializer.DeserializeAsync<TResponse>(stream, JsonOptions, timeout.Token)
                    .ConfigureAwait(false);
                return value is null
                    ? new(new(new WorkshopApiError(WorkshopApiErrorKind.InvalidResponse, "Steam sent an empty answer.")), false)
                    : new(new(value), false);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(
                new(new WorkshopApiError(
                    WorkshopApiErrorKind.Timeout,
                    $"Steam didn't answer within {_options.Timeout.TotalSeconds:0.###} s.")),
                true);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            return new(
                new(new WorkshopApiError(WorkshopApiErrorKind.Network, $"Couldn't reach Steam: {exception.Message}")),
                true);
        }
        catch (JsonException exception)
        {
            return new(
                new(new WorkshopApiError(
                    WorkshopApiErrorKind.InvalidResponse,
                    $"Steam's answer couldn't be read: {exception.Message}")),
                false);
        }
    }

    private void LogIfFailed<TResponse>(Uri uri, WorkshopApiResult<TResponse> result)
        where TResponse : class
    {
        if (!result.IsSuccess)
        {
            _logger.LogWarning(
                "Steam Web API call to {Uri} failed ({Kind}: {Message})",
                uri,
                result.Error.Kind,
                result.Error.Message);
        }
    }

    /// <summary>
    /// One attempt's outcome and whether a retry could help.
    /// </summary>
    private readonly record struct Attempt<TResponse>(WorkshopApiResult<TResponse> Result, bool Retryable)
        where TResponse : class;
}