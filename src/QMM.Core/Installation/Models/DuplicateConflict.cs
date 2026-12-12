using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Models;

/// <summary>
/// A mod being installed has the same <c>UniqueModName</c> as other folders (install path step 4).
/// </summary>
/// <param name="UniqueModName">The shared name.</param>
/// <param name="Title">The title of the mod being installed.</param>
/// <param name="Source">Where the mod being installed comes from (the install request's source).</param>
/// <param name="TargetFolder">The folder it installs into.</param>
/// <param name="OtherFolders">The other folders with that name.</param>
/// <param name="FoldersLosingUpdates">The other folders whose source QMM can update (Workshop, GitHub) when the new
/// source can't (an archive): replacing them switches the mod to a source without automatic updates.</param>
public sealed record DuplicateConflict(
    string UniqueModName,
    string Title,
    ModSource Source,
    string TargetFolder,
    IReadOnlyList<string> OtherFolders,
    IReadOnlyList<string> FoldersLosingUpdates);