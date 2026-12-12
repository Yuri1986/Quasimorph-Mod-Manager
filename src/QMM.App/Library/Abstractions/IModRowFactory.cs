using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Creates a library's rows: their title and source, the "New" badge for mods installed during this run that haven't
/// been selected since, and their update and back-up commands. Keeps the folders selected this run, so each library
/// takes its own (transient). Call it on the UI thread.
/// </summary>
public interface IModRowFactory
{
    /// <summary>
    /// Creates the row of <paramref name="mod" />; its load-order commands, Remove and the choice of rows to back up go
    /// to <paramref name="actions" />.
    /// </summary>
    /// <param name="mod">The scanned mod.</param>
    /// <param name="actions">The library the row belongs to.</param>
    /// <returns>The row.</returns>
    ModRowViewModel Create(InstalledMod mod, IModRowActions actions);

    /// <summary>
    /// Notes that <paramref name="row" /> was selected: its "New" badge goes, and the rows of its folder that later
    /// scans create show none.
    /// </summary>
    /// <param name="row">The selected row.</param>
    void MarkSeen(ModRowViewModel row);
}