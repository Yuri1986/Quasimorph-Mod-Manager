using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Exceptions;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdArchiveDownloader" /> on <see cref="IHttpRequestTimeout" /> and
/// <see cref="ILimitedStreamCopier" /> (without a size cap). Reports progress from the
/// <c>Content-Length</c> header, and fails when fewer or more bytes arrive than it announced; a partly written file is
/// deleted when the download fails or is cancelled.
/// </summary>
public sealed class SteamCmdArchiveDownloader : ISteamCmdArchiveDownloader
{
    private readonly IHttpRequestTimeout _requests;
    private readonly ILimitedStreamCopier _copier;
    private readonly IFileSystem _fileSystem;
    private readonly SteamCmdPlatform _platform;
    private readonly SteamCmdOptions _options;
    private readonly ILogger<SteamCmdArchiveDownloader> _logger;

    public SteamCmdArchiveDownloader(
        IHttpRequestTimeout requests,
        ILimitedStreamCopier copier,
        IFileSystem fileSystem,
        SteamCmdPlatform platform,
        SteamCmdOptions options,
        ILogger<SteamCmdArchiveDownloader> logger)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(copier);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _requests = requests;
        _copier = copier;
        _fileSystem = fileSystem;
        _platform = platform;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task DownloadAsync(
        string destinationFile,
        IProgress<double?>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(destinationFile);

        var uri = _platform.ArchiveUri;
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Downloading SteamCMD from {Uri}", uri);
        }

        var completed = false;
        try
        {
            await _requests.RunAsync(
                _options.ArchiveDownloadTimeout,
                (client, token) => DownloadToFileAsync(client, uri, destinationFile, progress, token),
                cancellationToken).ConfigureAwait(false);
            completed = true;
        }
        catch (HttpRequestTimedOutException exception)
        {
            throw new HttpRequestException(
                $"the download didn't finish within {_options.ArchiveDownloadTimeout.TotalMinutes:0.#} minutes",
                exception);
        }
        finally
        {
            if (!completed)
            {
                DeletePartialFile(destinationFile);
            }
        }
    }

    private async Task DownloadToFileAsync(
        HttpClient client,
        Uri uri,
        string destinationFile,
        IProgress<double?>? progress,
        CancellationToken cancellationToken)
    {
        using var response = await client
            .GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength;
        progress?.Report(total > 0 ? 0 : null);
        var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        await using (source.ConfigureAwait(false))
        {
            var target = _fileSystem.File.Create(destinationFile);
            await using (target.ConfigureAwait(false))
            {
                // No cap: the length check below catches a download that differs from what it announced.
                var budget = new ByteBudget(long.MaxValue, () => new HttpRequestException("the download is larger than any file can be"));
                await _copier.CopyAsync(
                        source,
                        target,
                        budget,
                        progress is null ? null : received => progress.Report(total > 0 ? Math.Min(1.0, (double)received / total.Value) : null),
                        cancellationToken)
                    .ConfigureAwait(false);

                if (total is { } expected && budget.Spent != expected)
                {
                    throw new HttpRequestException(
                        $"the download ended after {budget.Spent} of {expected} bytes");
                }
            }
        }
    }

    private void DeletePartialFile(string path)
    {
        try
        {
            _fileSystem.File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't delete the partial download {Path}", path);
        }
    }
}