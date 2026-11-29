namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Downloads Valve's SteamCMD archive for the running OS.
/// </summary>
public interface ISteamCmdArchiveDownloader
{
    /// <summary>
    /// Downloads the archive into <paramref name="destinationFile" />, replacing it.
    /// </summary>
    /// <param name="destinationFile">Where the archive is written.</param>
    /// <param name="progress">
    /// Receives the downloaded fraction (0 to 1), or <see langword="null" /> while the size is unknown.
    /// </param>
    /// <param name="cancellationToken">Stops the download.</param>
    /// <exception cref="HttpRequestException">The server couldn't be reached or answered with an error.</exception>
    /// <exception cref="IOException">The file couldn't be written.</exception>
    Task DownloadAsync(string destinationFile, IProgress<double?>? progress, CancellationToken cancellationToken);
}