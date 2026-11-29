namespace QMM.Core.Installation.Models;

/// <summary>
/// A mod being installed has the same <c>UniqueModName</c> as other folders (install path step 4).
/// </summary>
/// <param name="UniqueModName">The shared name.</param>
/// <param name="Title">The title of the mod being installed.</param>
/// <param name="TargetFolder">The folder it installs into.</param>
/// <param name="OtherFolders">The other folders with that name.</param>
public sealed record DuplicateConflict(
    string UniqueModName,
    string Title,
    string TargetFolder,
    IReadOnlyList<string> OtherFolders);