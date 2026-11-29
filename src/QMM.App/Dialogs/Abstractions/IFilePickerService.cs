using QMM.App.Dialogs.Models;

namespace QMM.App.Dialogs.Abstractions;

/// <summary>
/// Native file and folder pickers, returning local paths.
/// </summary>
public interface IFilePickerService
{
    /// <summary>
    /// Lets the user pick one folder.
    /// </summary>
    /// <param name="title">The picker's title.</param>
    /// <param name="startFolder">The folder to start in, or <see langword="null" /> for the system default.</param>
    /// <returns>The folder's local path, or <see langword="null" /> when the user cancelled.</returns>
    Task<string?> PickFolderAsync(string title, string? startFolder = null);

    /// <summary>
    /// Lets the user pick one file.
    /// </summary>
    /// <param name="title">The picker's title.</param>
    /// <param name="filters">The file types offered; empty allows any file.</param>
    /// <returns>The file's local path, or <see langword="null" /> when the user cancelled.</returns>
    Task<string?> PickFileAsync(string title, IReadOnlyList<FilePickerFilter> filters);
}