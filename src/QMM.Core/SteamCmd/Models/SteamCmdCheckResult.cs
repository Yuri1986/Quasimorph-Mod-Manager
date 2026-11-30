namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// The outcome of checking an installed SteamCMD.
/// </summary>
/// <param name="Problem">Why SteamCMD can't run, or <see langword="null" /> when it starts and exits cleanly.</param>
public sealed record SteamCmdCheckResult(SteamCmdProblem? Problem)
{
    /// <summary>
    /// Whether SteamCMD works.
    /// </summary>
    public bool IsSuccess => Problem is null;
}