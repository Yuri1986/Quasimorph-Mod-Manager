namespace QMM.App.Shell.Abstractions;

/// <summary>
/// Opens a folder in the OS file manager and explains a failure in an error dialog.
/// </summary>
public interface IFolderOpener
{
    /// <summary>
    /// Opens <paramref name="folder" />; shows an error dialog when that fails.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="description">What the folder is, for the error dialog's title (for example "the mods folder").</param>
    Task OpenAsync(string folder, string description);
}