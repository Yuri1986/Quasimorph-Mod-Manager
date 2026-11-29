namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// The outcome of one batched SteamCMD download.
/// </summary>
/// <param name="Items">One result per requested item, in the order requested.</param>
/// <param name="Problem">
/// A problem with SteamCMD itself (it couldn't start, libraries are missing), or <see langword="null" />. Items without
/// a result line carry it as their error.
/// </param>
public sealed record SteamCmdDownloadResult(IReadOnlyList<SteamCmdItemResult> Items, SteamCmdProblem? Problem);