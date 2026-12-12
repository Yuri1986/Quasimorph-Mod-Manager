using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using Microsoft.Extensions.Logging;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Exceptions;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubReleaseClient" /> on <see cref="IHttpRequestTimeout" />. The newest release is <c>/releases/latest</c>
/// (which skips drafts and pre-releases); with pre-releases it is the newest non-draft of <c>/releases</c>; a pinned
/// tag is <c>/releases/tags/&lt;tag&gt;</c>. Every answer is cached with its <c>ETag</c> through
/// <see cref="IGitHubResponseCache" />.
/// </summary>
public sealed class GitHubReleaseClient : IGitHubReleaseClient
{
    private static readonly JsonSerializerOptions JsonOptions = new();

    // 1 once the test API was announced; requests may run on several threads at once.
    private int _announcedTestApi;

    private readonly IHttpRequestTimeout _requests;
    private readonly IGitHubResponseCache _cache;
    private readonly IGitHubTokenStore _token;
    private readonly GitHubApiOptions _options;
    private readonly ILogger<GitHubReleaseClient> _logger;

    public GitHubReleaseClient(
        IHttpRequestTimeout requests,
        IGitHubResponseCache cache,
        IGitHubTokenStore token,
        GitHubApiOptions options,
        ILogger<GitHubReleaseClient> logger)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _requests = requests;
        _cache = cache;
        _token = token;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<GitHubReleaseLookup> GetReleaseAsync(
        string owner,
        string repository,
        string? tag,
        GitHubReleaseChannel channel,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(repository);
        var name = $"{owner}/{repository}";
        var basePath = $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(repository)}/releases";
        if (tag is not null)
        {
            var path = $"{basePath}/tags/{string.Join('/', tag.Split('/').Select(Uri.EscapeDataString))}";
            var lookup = await GetAsync<GitHubRelease>(path, name, $"{name} has no release tagged {tag}.", cancellationToken).ConfigureAwait(false);
            return lookup.Value is { Draft: false } release
                ? GitHubReleaseLookup.Found(release)
                : GitHubReleaseLookup.Failed(lookup.Error ?? NothingPublished($"{name} has no published release tagged {tag}."));
        }

        if (channel == GitHubReleaseChannel.Stable)
        {
            var latest = await GetAsync<GitHubRelease>($"{basePath}/latest", name, $"{name} has no published release, or the repository doesn't exist.", cancellationToken).ConfigureAwait(false);
            return latest.Value is { } release ? GitHubReleaseLookup.Found(release) : GitHubReleaseLookup.Failed(latest.Error!);
        }

        var list = await ListReleasesAsync(owner, repository, _options.ReleasesPageSize, cancellationToken).ConfigureAwait(false);
        return !list.IsSuccess
            ? GitHubReleaseLookup.Failed(list.Error)
            : list.Releases.Count == 0
                ? GitHubReleaseLookup.Failed(NothingPublished($"{name} has no published release."))
                : GitHubReleaseLookup.Found(list.Releases[0]);
    }

    /// <inheritdoc />
    public async Task<GitHubReleaseListLookup> ListReleasesAsync(
        string owner,
        string repository,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(repository);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, 100);
        var name = $"{owner}/{repository}";
        var page = string.Create(
            CultureInfo.InvariantCulture,
            $"repos/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(repository)}/releases?per_page={pageSize}");
        var list = await GetAsync<List<GitHubRelease>>(page, name, $"The repository {name} doesn't exist.", cancellationToken).ConfigureAwait(false);
        return list.Value is not { } releases
            ? GitHubReleaseListLookup.Failed(list.Error!)
            : GitHubReleaseListLookup.Found([.. releases
            .Where(release => !release.Draft && release.PublishedAt is not null)
            .OrderByDescending(release => release.PublishedAt)]);
    }

    // A test-only API address (--github-api) is logged as a warning once per run, like the other test switches.
    private void AnnounceTestApi()
    {
        if (_options.BaseAddress == GitHubApiOptions.GitHubBaseAddress || Interlocked.Exchange(ref _announcedTestApi, 1) == 1)
        {
            return;
        }

        _logger.LogWarning("GitHub requests go to the test API {GitHubApi} (--github-api), not to GitHub", _options.BaseAddress);
    }

    private static GitHubApiError NotFound(string message) => new(GitHubApiErrorKind.NotFound, message);

    // GitHub answered, but with nothing QMM may install (a draft, an empty list): no request failed, so this is the
    // only place that logs it.
    private GitHubApiError NothingPublished(string message)
    {
        _logger.LogWarning("GitHub has no release to use: {Message}", message);
        return NotFound(message);
    }

    private async Task<Answer<T>> GetAsync<T>(string path, string name, string notFoundMessage, CancellationToken cancellationToken)
        where T : class
    {
        AnnounceTestApi();
        var uri = new Uri(_options.BaseAddress, path);
        var key = uri.AbsoluteUri;
        var cached = await _cache.GetAsync(key, cancellationToken).ConfigureAwait(false);
        try
        {
            return await _requests.RunAsync(
                _options.Timeout,
                (client, token) => SendAsync<T>(client, uri, key, cached, name, notFoundMessage, token),
                cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestTimedOutException)
        {
            var message = $"GitHub didn't answer within {_options.Timeout.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture)} s.";
            _logger.LogWarning("GitHub request {Uri} timed out", uri);
            return new Answer<T>(null, new GitHubApiError(GitHubApiErrorKind.Timeout, message));
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            _logger.LogWarning(exception, "GitHub request {Uri} failed", uri);
            return new Answer<T>(null, new GitHubApiError(GitHubApiErrorKind.Network, $"Couldn't reach GitHub: {exception.Message}"));
        }
    }

    private async Task<Answer<T>> SendAsync<T>(
        HttpClient client,
        Uri uri,
        string key,
        GitHubCacheEntry? cached,
        string name,
        string notFoundMessage,
        CancellationToken cancellationToken)
        where T : class
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        if (_token.Get() is { } secret)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        }

        if (cached is not null)
        {
            request.Headers.TryAddWithoutValidation("If-None-Match", cached.ETag);
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("GET {Uri}", uri);
        }

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotModified && cached is not null)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("{Uri} is unchanged; using the cached answer", uri);
            }

            return Parse<T>(cached.Body, name);
        }

        if (!response.IsSuccessStatusCode)
        {
            var error = ToError(response, name, notFoundMessage);
            _logger.LogWarning("GitHub request {Uri} failed ({Kind}): {Message}", uri, error.Kind, error.Message);
            return new Answer<T>(null, error);
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var answer = Parse<T>(body, name);
        if (answer.Value is not null && response.Headers.ETag is { } etag)
        {
            await _cache.SetAsync(key, new GitHubCacheEntry(etag.ToString(), body), CancellationToken.None).ConfigureAwait(false);
        }

        return answer;
    }

    private Answer<T> Parse<T>(string body, string name)
        where T : class
    {
        try
        {
            if (JsonSerializer.Deserialize<T>(body, JsonOptions) is { } value)
            {
                return new Answer<T>(value, null);
            }

            _logger.LogWarning("GitHub sent an empty answer for {Repository}", name);
            return new Answer<T>(null, new GitHubApiError(GitHubApiErrorKind.InvalidResponse, $"GitHub sent an empty answer for {name}."));
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "GitHub's answer for {Repository} couldn't be read", name);
            return new Answer<T>(null, new GitHubApiError(
                GitHubApiErrorKind.InvalidResponse,
                $"GitHub's answer for {name} couldn't be read: {exception.Message}"));
        }
    }

    private static GitHubApiError ToError(HttpResponseMessage response, string name, string notFoundMessage)
    {
        var status = response.StatusCode;
        if (status == HttpStatusCode.TooManyRequests
            || (status == HttpStatusCode.Forbidden && Header(response, "X-RateLimit-Remaining") == "0"))
        {
            var resetAt = long.TryParse(Header(response, "X-RateLimit-Reset"), NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : (DateTimeOffset?)null;
            var when = resetAt is { } reset
                ? reset.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture)
                : "a while";
            return new GitHubApiError(GitHubApiErrorKind.RateLimited, $"GitHub rate limit reached, try again after {when}.", resetAt);
        }

        return status switch
        {
            HttpStatusCode.NotFound => new GitHubApiError(GitHubApiErrorKind.NotFound, notFoundMessage),
            HttpStatusCode.Unauthorized => new GitHubApiError(
                GitHubApiErrorKind.Unauthorized,
                "GitHub refused the stored GitHub token (HTTP 401). Replace or clear it in Settings."),
            _ => new GitHubApiError(
                GitHubApiErrorKind.HttpStatus,
                string.Create(CultureInfo.InvariantCulture, $"GitHub answered HTTP {(int)status} ({status}) for {name}.")),
        };
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;

    /// <summary>
    /// A parsed answer or the error.
    /// </summary>
    private sealed record Answer<T>(T? Value, GitHubApiError? Error)
        where T : class;
}