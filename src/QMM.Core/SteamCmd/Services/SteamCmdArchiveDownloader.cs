using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.Core.Http.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdArchiveDownloader" /> on the named HTTP client. Reports progress from the
/// <c>Content-Length</c> header, and fails when fewer or more bytes arrive than it announced; a partly written file is
/// deleted when the download fails or is cancelled.
/// </summary>
public sealed class SteamCmdArchiveDownloader : ISteamCmdArchiveDownloader
{
    private const int BufferSize = 81920;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IFileSystem _fileSystem;
    private readonly ISteamCmdPlatform _platform;
    private readonly SteamCmdOptions _options;
    private readonly ILogger<SteamCmdArchiveDownloader> _logger;

    public SteamCmdArchiveDownloader(
        IHttpClientFactory httpClientFactory,
        IFileSystem fileSystem,
        ISteamCmdPlatform platform,
        SteamCmdOptions options,
        ILogger<SteamCmdArchiveDownloader> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClientFactory);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _httpClientFactory = httpClientFactory;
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

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.ArchiveDownloadTimeout);
        try
        {
            using var client = _httpClientFactory.CreateClient(HttpClientNames.Default);
            client.Timeout = Timeout.InfiniteTimeSpan;
            using var response = await client
                .GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                .ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var total = response.Content.Headers.ContentLength;
            progress?.Report(total > 0 ? 0 : null);
            var source = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            await using (source.ConfigureAwait(false))
            {
                var target = _fileSystem.File.Create(destinationFile);
                await using (target.ConfigureAwait(false))
                {
                    var buffer = new byte[BufferSize];
                    long received = 0;
                    int read;
                    while ((read = await source.ReadAsync(buffer, timeout.Token).ConfigureAwait(false)) > 0)
                    {
                        await target.WriteAsync(buffer.AsMemory(0, read), timeout.Token).ConfigureAwait(false);
                        received += read;
                        progress?.Report(total > 0 ? Math.Min(1.0, (double)received / total.Value) : null);
                    }

                    if (total is { } expected && received != expected)
                    {
                        throw new HttpRequestException(
                            $"the download ended after {received} of {expected} bytes");
                    }
                }
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            DeletePartialFile(destinationFile);
            throw new HttpRequestException(
                $"the download didn't finish within {_options.ArchiveDownloadTimeout.TotalMinutes:0.#} minutes");
        }
        catch
        {
            DeletePartialFile(destinationFile);
            throw;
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