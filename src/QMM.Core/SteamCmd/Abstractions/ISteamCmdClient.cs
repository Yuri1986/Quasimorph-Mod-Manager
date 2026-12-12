using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Downloads Workshop items with SteamCMD, anonymously, in batched calls.
/// </summary>
public interface ISteamCmdClient
{
    /// <summary>
    /// Runs <c>+login anonymous +workshop_download_item 2059170 &lt;id&gt; ... +quit</c> with the SteamCMD folder
    /// from the settings, streaming its output to the log. Many items are split into several runs.
    /// </summary>
    /// <param name="ids">The Workshop item IDs; duplicates are downloaded once.</param>
    /// <param name="progress">
    /// Told each run's stage as it changes (starting, SteamCMD updating itself, connecting, downloading an item), and,
    /// when the items are split into several batches, which items each batch downloads.
    /// </param>
    /// <param name="cancellationToken">Kills SteamCMD; later runs don't start.</param>
    /// <returns>One result per distinct ID, in the order given.</returns>
    /// <exception cref="SteamCmdDownloadCancelledException">
    /// <paramref name="cancellationToken" /> was cancelled: an <see cref="OperationCanceledException" /> that names the
    /// items already downloaded, whose copies the caller deletes.
    /// </exception>
    Task<SteamCmdDownloadResult> DownloadAsync(
        IEnumerable<ulong> ids,
        IProgress<string>? progress,
        CancellationToken cancellationToken);
}