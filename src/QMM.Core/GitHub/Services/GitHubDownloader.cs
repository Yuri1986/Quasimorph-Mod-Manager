using System.Globalization;
using System.IO.Abstractions;
using System.Net.Http.Headers;

using Microsoft.Extensions.Logging;

using QMM.Core.Archives.Models;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Exceptions;
using QMM.Core.GitHub.Models;
using QMM.Core.Http.Models;

namespace QMM.Core.GitHub.Services;

/// <summary>
/// <see cref="IGitHubDownloader" /> on the named HTTP client, which follows redirects. A partly written file is
/// deleted when the download fails.
/// </summary>
public sealed class GitHubDownloader(
    IHttpClientFactory httpClientFactory,
    IFileSystem fileSystem,
    IGitHubTokenStore token,
    GitHubApiOptions options,
    ArchiveLimits limits,
    ILogger<GitHubDownloader> logger) : IGitHubDownloader
{
    /// <inheritdoc />
    public async Task DownloadAsync(
        Uri url,
        string filePath,
        IProgress<GitHubDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(url);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var name = fileSystem.Path.GetFileName(filePath);
        try
        {
            await DownloadCoreAsync(url, filePath, name, progress, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            DeletePartial(filePath);
            throw new GitHubDownloadException($"Couldn't download {name}: {exception.Message}", exception);
        }
        catch
        {
            DeletePartial(filePath);
            throw;
        }
    }

    private async Task DownloadCoreAsync(
        Uri url,
        string filePath,
        string name,
        IProgress<GitHubDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient(HttpClientNames.Default);
        // A large download may take long; the user cancels it rather than a fixed timeout.
        client.Timeout = Timeout.InfiniteTimeSpan;
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/octet-stream"));
        // Only the API host gets the token (the source archive comes from there); the redirect target never does.
        if (string.Equals(url.Host, options.BaseAddress.Host, StringComparison.OrdinalIgnoreCase) && token.Get() is { } secret)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Downloading {DownloadUrl}", url);
        }

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new GitHubDownloadException(string.Create(
                CultureInfo.InvariantCulture,
                $"Couldn't download {name}: GitHub answered HTTP {(int)response.StatusCode} ({response.StatusCode})."));
        }

        var total = response.Content.Headers.ContentLength;
        if (total > limits.MaxTotalBytes)
        {
            throw new GitHubDownloadException($"{name} is larger than {limits.MaxTotalSizeText}, so it wasn't downloaded.");
        }

        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var output = fileSystem.File.Create(filePath);
        var buffer = new byte[81920];
        long received = 0;
        int read;
        progress?.Report(new GitHubDownloadProgress(0, total));
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            received += read;
            if (received > limits.MaxTotalBytes)
            {
                throw new GitHubDownloadException($"{name} is larger than {limits.MaxTotalSizeText}, so it wasn't downloaded.");
            }

            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            progress?.Report(new GitHubDownloadProgress(received, total));
        }
    }

    private void DeletePartial(string filePath)
    {
        try
        {
            if (fileSystem.File.Exists(filePath))
            {
                fileSystem.File.Delete(filePath);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Couldn't delete the partial download {DownloadFile}", filePath);
        }
    }
}