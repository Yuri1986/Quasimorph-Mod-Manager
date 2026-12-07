namespace QMM.App.Library.Models;

/// <summary>
/// The library's selection before a scan replaces the rows, by folder, so the new rows of the same folders can be
/// selected again.
/// </summary>
/// <param name="SelectedFolder">The folder of the mod the details panel showed, or <see langword="null" />.</param>
/// <param name="InactiveFolders">The folders of the selected rows of the Inactive list.</param>
/// <param name="ActiveFolders">The folders of the selected rows of the Active list.</param>
public sealed record LibrarySelectionSnapshot(
    string? SelectedFolder,
    IReadOnlySet<string> InactiveFolders,
    IReadOnlySet<string> ActiveFolders);