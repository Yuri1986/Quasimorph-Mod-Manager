using QMM.Core.Library.Models;

namespace QMM.Core.Installation.Abstractions;

/// <summary>
/// One mod that a source (Workshop, GitHub, archive) has put in a staging folder and hands to
/// <see cref="IModInstaller" />. The installer runs the same steps for every source and asks the source only for the
/// parts that differ (spec "Install path"), so a new source never changes the installer.
/// </summary>
public interface IModSource
{
    /// <summary>
    /// The folder holding the mod: its root, or a folder with exactly one subfolder that is the root.
    /// </summary>
    string SourceFolder { get; }

    /// <summary>
    /// The title recorded in state; empty to use the manifest's <c>UniqueModName</c>.
    /// </summary>
    string Title { get; }

    /// <summary>
    /// The source recorded in state (kind and fields).
    /// </summary>
    ModSource Source { get; }

    /// <summary>
    /// The Workshop item's <c>time_updated</c> from the same API answer used for the update check;
    /// <see langword="null" /> for an unknown baseline or a source without one.
    /// </summary>
    DateTimeOffset? TimeUpdated { get; }

    /// <summary>
    /// Whether the mod can take over an untracked manual folder whose manifest has the same <c>UniqueModName</c>
    /// (install path step 3.2; Workshop items only). Other sources leave such a folder to the duplicate check.
    /// </summary>
    bool AdoptsByUniqueModName { get; }

    /// <summary>
    /// Whether the state entry <paramref name="entry" /> records this same mod, so its folder is reused (step 3.1). For
    /// example the same Workshop ID, the same GitHub owner and repository, or (for a GitHub update) that one mod's own
    /// folder.
    /// </summary>
    bool IsSameMod(ModStateEntry entry);

    /// <summary>
    /// Whether the untracked folder <paramref name="folder" /> is an existing install of this mod by its name (step
    /// 3.2), for example <c>^&lt;id&gt;( |$)</c> for a Workshop item.
    /// </summary>
    bool IsOwnFolderName(string folder);

    /// <summary>
    /// The folder name for a new install (step 3.3), already sanitized; empty to use the sanitized
    /// <c>UniqueModName</c>.
    /// </summary>
    string GetNewFolderName(ModManifest manifest);

    /// <summary>
    /// The new folder name to try when <paramref name="folderName" /> holds a different mod (step 3.3), with
    /// <paramref name="number" /> starting at 2: <c>"name (2)"</c> for a Workshop item, <c>"name-2"</c> for an archive
    /// or GitHub mod.
    /// </summary>
    string GetNumberedFolderName(string folderName, int number);

    /// <summary>
    /// Deletes what the source downloaded or extracted (step 9). Called only after the mod's state was recorded.
    /// </summary>
    Task CleanUpAsync(CancellationToken cancellationToken);
}