using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Abstractions;

/// <summary>
/// The bookkeeping after a mod's new folder is in place (install steps 6 and 7): records it in <c>state.json</c>,
/// sends the folders it replaces to the trash and adds it to <c>Order</c> in <c>modprefs.json</c>. The install already
/// counts as done, so nothing here is cancelled and each failure is logged once and becomes a warning.
/// </summary>
public interface IInstallBookkeeper
{
    /// <summary>
    /// Records <paramref name="entry" />, trashes each of <paramref name="foldersToReplace" /> (folder names under
    /// <paramref name="modsFolder" />) and forgets it in <c>state.json</c>, then appends the mod's
    /// <c>UniqueModName</c> to <c>Order</c> when it isn't there yet: inactive (also in <c>Disabled</c>) when
    /// <paramref name="reason" /> is a new folder, active when it updates a folder already there (whose new version may
    /// carry another <c>UniqueModName</c>).
    /// </summary>
    Task<InstallBookkeeping> RecordAsync(
        string modsFolder,
        ModStateEntry entry,
        TargetFolderReason reason,
        IReadOnlyList<string> foldersToReplace);
}