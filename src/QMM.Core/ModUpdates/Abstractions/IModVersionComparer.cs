using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Abstractions;

/// <summary>
/// The update rules of the spec's "Mod updates" section, in one place for the update check and the library status.
/// </summary>
public interface IModVersionComparer
{
    /// <summary>
    /// Whether <paramref name="remote" /> is newer than what is installed in <paramref name="mod" />. A Workshop mod is
    /// outdated when the remote <c>time_updated</c> is newer than the recorded baseline; one with an unknown baseline
    /// never is. A GitHub mod is outdated when the release's tag differs from the installed one and it was published
    /// later (or the installed release's date is unknown); a pinned one never is. Archive and manual mods never are.
    /// </summary>
    bool IsOutdated(InstalledMod mod, RemoteModVersion remote);
}