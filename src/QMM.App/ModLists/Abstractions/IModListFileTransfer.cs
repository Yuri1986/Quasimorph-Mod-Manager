using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Abstractions;

/// <summary>
/// Mod list ▾ → Import from file... and Export to file... (spec "Mod lists"): the file pickers, the list files and the
/// error dialogs.
/// </summary>
public interface IModListFileTransfer
{
    /// <summary>
    /// Asks for a list file and reads it.
    /// </summary>
    /// <returns>The list as the file names it, or <see langword="null" /> when the user cancelled or the file couldn't be
    /// read (the error was shown).</returns>
    Task<ModList?> ImportAsync();

    /// <summary>
    /// Asks where to save the list named <paramref name="name" /> (suggesting that name as the file name) and writes the
    /// list <paramref name="compose" /> returns. A failed write is shown in an error dialog.
    /// </summary>
    Task ExportAsync(string name, Func<ModList> compose);
}