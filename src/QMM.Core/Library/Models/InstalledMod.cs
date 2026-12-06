namespace QMM.Core.Library.Models;

/// <summary>
/// One folder in the mods folder, as the scanner found it.
/// </summary>
/// <param name="Folder">The folder's name.</param>
/// <param name="FolderPath">The folder's full path.</param>
/// <param name="Manifest">The folder's manifest, or why there is none.</param>
/// <param name="Source">The detected source: from QMM state, else a Workshop ID in the folder name, else manual.</param>
/// <param name="State">QMM's state entry for the folder, if it has one.</param>
/// <param name="ThumbnailPath">The folder's <c>thumbnail.png</c>, if it has one.</param>
public sealed record InstalledMod(
    string Folder,
    string FolderPath,
    ManifestReadResult Manifest,
    ModSource Source,
    ModStateEntry? State,
    string? ThumbnailPath)
{
    /// <summary>
    /// The manifest's <c>UniqueModName</c>, or <see langword="null" /> when the manifest is missing or invalid.
    /// </summary>
    public string? UniqueModName => Manifest.Manifest?.UniqueModName;

    /// <summary>
    /// The title to report for the mod: the title in QMM state, else <paramref name="remoteTitle" /> (for example
    /// Steam's), else the manifest's <c>UniqueModName</c>, else the folder name. Blank titles are skipped.
    /// </summary>
    public string DisplayTitle(string? remoteTitle = null) =>
        !string.IsNullOrWhiteSpace(State?.Title)
            ? State.Title
            : !string.IsNullOrWhiteSpace(remoteTitle)
            ? remoteTitle
            : UniqueModName ?? Folder;
}