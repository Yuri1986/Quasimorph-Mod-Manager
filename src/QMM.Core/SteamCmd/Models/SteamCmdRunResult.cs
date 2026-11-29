namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// The outcome of one SteamCMD run.
/// </summary>
/// <param name="ExitCode">SteamCMD's exit code, or <see langword="null" /> when it couldn't be started.</param>
/// <param name="Problem">
/// Why SteamCMD couldn't run (it couldn't be started, or libraries are missing), or <see langword="null" />. A
/// non-zero exit code alone isn't a problem here; the caller decides what it means.
/// </param>
public sealed record SteamCmdRunResult(int? ExitCode, SteamCmdProblem? Problem);