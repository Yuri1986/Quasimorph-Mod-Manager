using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.Logging;

using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Exceptions;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Core.WorkshopApi.Services;

/// <summary>
/// Posts form data to the Steam Web API with a per-attempt timeout (<see cref="IHttpRequestTimeout" />) and one retry
/// for network errors, timeouts, HTTP 5xx and 429 (<see cref="PostWithOneRetryAsync{TResponse}" />). Other failures
/// are returned at once as a <see cref="WorkshopApiError" />. This is the only HTTP client in QMM that retries.
/// </summary>
public sealed class SteamWebApiTransport : IWorkshopApiTransport
{
    // Steam sends its flags (banned) as 0/1, so every bool in an answer is read as a Steam flag.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new SteamFlagJsonConverter() },
    };

    private readonly IHttpRequestTimeout _requests;
    private readonly WorkshopApiOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<SteamWebApiTransport> _logger;

    public SteamWebApiTransport(
        IHttpRequestTimeout requests,
        WorkshopApiOptions options,
        TimeProvider time,
        ILogger<SteamWebApiTransport> logger)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _requests = requests;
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

        return await PostWithOneRetryAsync<TResponse>(new Uri(_options.BaseAddress, path), form, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// The retry policy: an attempt that failed in a way a second try can fix (network error, timeout, HTTP 5xx or
    /// 429; see <see cref="Attempt{TResponse}.Retryable" />) is repeated once after
    /// <see cref="WorkshopApiOptions.RetryDelay" />; the second attempt's result is final.
    /// </summary>
    private async Task<WorkshopApiResult<TResponse>> PostWithOneRetryAsync<TResponse>(
        Uri uri,
        IReadOnlyList<KeyValuePair<string, string>> form,
        CancellationToken cancellationToken)
        where TResponse : class
    {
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
        try
        {
            return await _requests.RunAsync(
                _options.Timeout,
                (client, token) => PostAttemptAsync<TResponse>(client, uri, form, token),
                cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestTimedOutException)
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

    private async Task<Attempt<TResponse>> PostAttemptAsync<TResponse>(
        HttpClient client,
        Uri uri,
        IReadOnlyList<KeyValuePair<string, string>> form,
        CancellationToken cancellationToken)
        where TResponse : class
    {
        using var content = new FormUrlEncodedContent(form);
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("POST {Uri}", uri);
        }

        using var response = await client.PostAsync(uri, content, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            var status = response.StatusCode;
            var retryable = (int)status >= 500 || status == HttpStatusCode.TooManyRequests;
            return new(
                new(new WorkshopApiError(
                    WorkshopApiErrorKind.HttpStatus,
                    $"Steam answered HTTP {(int)status} ({status}).")),
                retryable);
        }

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using (stream.ConfigureAwait(false))
        {
            var value = await JsonSerializer.DeserializeAsync<TResponse>(stream, JsonOptions, cancellationToken)
                .ConfigureAwait(false);
            return value is null
                ? new(new(new WorkshopApiError(WorkshopApiErrorKind.InvalidResponse, "Steam sent an empty answer.")), false)
                : new(new(value), false);
        }
    }

    // Debug only: every caller of the Workshop API logs a failed call where it handles it.
    private void LogIfFailed<TResponse>(Uri uri, WorkshopApiResult<TResponse> result)
        where TResponse : class
    {
        if (!result.IsSuccess && _logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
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