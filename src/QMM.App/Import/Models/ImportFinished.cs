using QMM.App.Dialogs.Models;

namespace QMM.App.Import.Models;

/// <summary>
/// The chosen mods of an archive or folder went through the install path. A mod is installed, failed, or was cancelled
/// at the duplicate check (counted in <see cref="Selected" /> only).
/// </summary>
/// <param name="Name">The archive's or folder's file name.</param>
/// <param name="Selected">How many mods were chosen (all of them when there was one).</param>
/// <param name="Installed">The installed mods' names (UniqueModName, or the path inside the archive).</param>
/// <param name="Failures">The mods that failed and why.</param>
/// <param name="Warnings">The installer's warnings for the installed mods.</param>
public sealed record ImportFinished(
    string Name,
    int Selected,
    IReadOnlyList<string> Installed,
    IReadOnlyList<BatchFailure> Failures,
    IReadOnlyList<string> Warnings) : ImportOutcome(Name);