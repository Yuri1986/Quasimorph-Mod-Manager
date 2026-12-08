using QMM.Core.Library.Models;

namespace QMM.Core.ModBackups.Models;

/// <summary>
/// The mod a backup holds, as QMM knew it when the backup was made.
/// </summary>
/// <param name="Folder">The mod's folder name under the mods folder; the backup holds the folder under this name.</param>
/// <param name="Title">The title shown in the library.</param>
/// <param name="UniqueModName">The manifest's <c>UniqueModName</c>.</param>
/// <param name="Source">Where the mod came from (Workshop ID, GitHub repository and release, archive, manual).</param>
/// <param name="TimeUpdated">The Workshop item's <c>time_updated</c> of the installed copy; <see langword="null" />
/// when unknown or not a Workshop item.</param>
/// <param name="InstalledAt">When QMM installed the mod; <see langword="null" /> when QMM doesn't track it.</param>
public sealed record ModBackupEntry(
    string Folder,
    string Title,
    string UniqueModName,
    ModSource Source,
    DateTimeOffset? TimeUpdated,
    DateTimeOffset? InstalledAt);