using QMM.Core.SteamCmd.Models;

namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Downloads Workshop items with SteamCMD, anonymously, in one batched call.
/// </summary>
public interface ISteamCmdClient
{
    /// <summary>
    /// Runs <c>+login anonymous +workshop_download_item 2059170 &lt;id&gt; ... +quit</c> with the SteamCMD folder
    /// from the settings, streaming its output to the log.
    /// </summary>
    /// <param name="ids">The Workshop item IDs; duplicates are downloaded once.</param>
    /// <param name="cancellationToken">Kills SteamCMD.</param>
    /// <returns>One result per distinct ID, in the order given.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<SteamCmdDownloadResult> DownloadAsync(IEnumerable<ulong> ids, CancellationToken cancellationToken);
}