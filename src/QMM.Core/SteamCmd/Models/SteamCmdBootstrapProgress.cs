namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// How far installing SteamCMD is.
/// </summary>
/// <param name="Stage">The current step.</param>
/// <param name="Fraction">How much of the step is done (0 to 1), or <see langword="null" /> when unknown.</param>
public sealed record SteamCmdBootstrapProgress(SteamCmdBootstrapStage Stage, double? Fraction);