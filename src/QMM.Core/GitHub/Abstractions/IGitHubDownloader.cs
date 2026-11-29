using QMM.Core.GitHub.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Downloads a release file over HTTPS, following GitHub's redirect to its file host.
/// </summary>
public interface IGitHubDownloader
{
    /// <summary>
    /// Saves <paramref name="url" /> as <paramref name="filePath" />. The download is capped at the archive size limit.
    /// The stored token is sent only to <c>api.github.com</c>.
    /// </summary>
    /// <param name="url">The file's address.</param>
    /// <param name="filePath">Where to save it; its folder must exist.</param>
    /// <param name="progress">Receives the bytes received so far and the total (when GitHub says).</param>
    /// <param name="cancellationToken">Stops the download.</param>
    /// <exception cref="Exceptions.GitHubDownloadException">The file couldn't be downloaded.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task DownloadAsync(Uri url, string filePath, IProgress<GitHubDownloadProgress>? progress, CancellationToken cancellationToken);
}
