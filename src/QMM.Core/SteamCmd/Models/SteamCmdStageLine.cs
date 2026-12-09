namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// An output line that tells how far a SteamCMD run has got.
/// </summary>
/// <param name="Stage">The stage the line belongs to.</param>
/// <param name="ItemId">For <see cref="SteamCmdStage.Downloading" />: the item being downloaded.</param>
/// <param name="Percent">For <see cref="SteamCmdStage.Updating" />: how far the update is, when the line says.</param>
public sealed record SteamCmdStageLine(SteamCmdStage Stage, ulong? ItemId = null, int? Percent = null);