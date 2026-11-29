namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// The outcome of installing SteamCMD.
/// </summary>
/// <param name="Problem">Why it failed, or <see langword="null" /> when SteamCMD is ready.</param>
public sealed record SteamCmdBootstrapResult(SteamCmdProblem? Problem)
{
    /// <summary>
    /// Whether SteamCMD is installed and has updated itself.
    /// </summary>
    public bool IsSuccess => Problem is null;
}