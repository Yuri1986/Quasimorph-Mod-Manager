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

    /// <summary>
    /// Lets the user pick one or more files.
    /// </summary>
    /// <param name="title">The picker's title.</param>
    /// <param name="filters">The file types offered; empty allows any file.</param>
    /// <returns>The files' local paths in the picker's order, or an empty list when the user cancelled.</returns>
    Task<IReadOnlyList<string>> PickFilesAsync(string title, IReadOnlyList<FilePickerFilter> filters);

    /// <summary>
    /// Lets the user choose where to save a file.
    /// </summary>
    /// <param name="title">The picker's title.</param>
    /// <param name="suggestedName">The file name offered, with its extension.</param>
    /// <param name="filters">The file types offered, the default first.</param>
    /// <returns>The chosen local path, or <see langword="null" /> when the user cancelled.</returns>
    Task<string?> SaveFileAsync(string title, string suggestedName, IReadOnlyList<FilePickerFilter> filters);
}