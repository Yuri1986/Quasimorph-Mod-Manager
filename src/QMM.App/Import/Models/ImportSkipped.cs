namespace QMM.App.Import.Models;

/// <summary>
/// The user closed the mod picker without choosing a mod, so nothing was installed from the archive or folder.
/// </summary>
/// <param name="Name">The archive's or folder's file name.</param>
public sealed record ImportSkipped(string Name) : ImportOutcome(Name);