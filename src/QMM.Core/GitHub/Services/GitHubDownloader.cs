using System.Globalization;
using System.IO.Abstractions;
using System.Net.Http.Headers;

using Microsoft.Extensions.Logging;

using QMM.Core.Archives.Models;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Exceptions;
using QMM.Core.GitHub.Models;
using QMM.Core.Http.Abstractions;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubDownloader" /> on <see cref="IHttpRequestTimeout" /> without a timeout (a large download may take
/// long; the user cancels it instead), with the named client, which follows redirects. A partly written file is
/// deleted when the download fails.
/// </summary>
public sealed class GitHubDownloader : IGitHubDownloader
{
    private readonly IHttpRequestTimeout _requests;
    private readonly IFileSystem _fileSystem;
    private readonly ILimitedStreamCopier _copier;
    private readonly IGitHubTokenStore _token;
    private readonly GitHubApiOptions _options;
    private readonly ArchiveLimits _limits;
    private readonly ILogger<GitHubDownloader> _logger;

    public GitHubDownloader(
        IHttpRequestTimeout requests,
        IFileSystem fileSystem,
        ILimitedStreamCopier copier,
        IGitHubTokenStore token,
        GitHubApiOptions options,
        ArchiveLimits limits,
        ILogger<GitHubDownloader> logger)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(copier);
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(logger);
        _requests = requests;
        _fileSystem = fileSystem;
        _copier = copier;
        _token = token;
        _options = options;
        _limits = limits;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task DownloadAsync(
        Uri url,
        string filePath,
        IProgress<GitHubDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(url);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var name = _fileSystem.Path.GetFileName(filePath);
        var completed = false;
        try
        {
            await _requests.RunAsync(
                Timeout.InfiniteTimeSpan,
                (client, token) => DownloadCoreAsync(client, url, filePath, name, progress, token),
                cancellationToken).ConfigureAwait(false);
            completed = true;
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or UnauthorizedAccessException)
        {
            throw new GitHubDownloadException($"Couldn't download {name}: {exception.Message}", exception);
        }
        finally
        {
            if (!completed)
            {
                DeletePartial(filePath);
            }
        }
    }

    private async Task DownloadCoreAsync(
        HttpClient client,
        Uri url,
        string filePath,
        string name,
        IProgress<GitHubDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/octet-stream"));
        // Only the API host gets the token (the source archive comes from there); the redirect target never does.
        if (string.Equals(url.Host, _options.BaseAddress.Host, StringComparison.OrdinalIgnoreCase) && _token.Get() is { } secret)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Downloading {DownloadUrl}", url);
        }

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new GitHubDownloadException(string.Create(
                CultureInfo.InvariantCulture,
                $"Couldn't download {name}: GitHub answered HTTP {(int)response.StatusCode} ({response.StatusCode})."));
        }

        var total = response.Content.Headers.ContentLength;
        if (total > _limits.MaxTotalBytes)
        {
            throw TooLarge(name);
        }

        var input = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using var inputScope = input.ConfigureAwait(false);
        var output = _fileSystem.File.Create(filePath);
        await using var outputScope = output.ConfigureAwait(false);
        progress?.Report(new GitHubDownloadProgress(0, total));
        await _copier.CopyAsync(
                input,
                output,
                new ByteBudget(_limits.MaxTotalBytes, () => TooLarge(name)),
                progress is null ? null : received => progress.Report(new GitHubDownloadProgress(received, total)),
                cancellationToken)
            .ConfigureAwait(false);
    }

    private GitHubDownloadException TooLarge(string name) =>
        new($"{name} is larger than {_limits.MaxTotalSizeText}, so it wasn't downloaded.");

    private void DeletePartial(string filePath)
    {
        try
        {
            if (_fileSystem.File.Exists(filePath))
            {
                _fileSystem.File.Delete(filePath);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't delete the partial download {DownloadFile}", filePath);
        }
    }
}