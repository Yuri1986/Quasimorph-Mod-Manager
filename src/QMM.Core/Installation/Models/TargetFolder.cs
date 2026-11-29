namespace QMM.Core.Installation.Models;

/// <summary>
/// The folder a mod installs into.
/// </summary>
/// <param name="Folder">The folder's name under the mods folder.</param>
/// <param name="Reason">Why it was chosen.</param>
public sealed record TargetFolder(string Folder, TargetFolderReason Reason);