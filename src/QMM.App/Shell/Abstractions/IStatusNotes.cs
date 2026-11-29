using System.Collections.ObjectModel;

namespace QMM.App.Shell.Abstractions;

/// <summary>
/// The short notes shown in the main window's status bar, for problems that don't need a dialog (for example
/// "Couldn't check for updates: offline"). Safe to call from any thread.
/// </summary>
public interface IStatusNotes
{
    /// <summary>
    /// The notes, oldest first. Changes on the UI thread.
    /// </summary>
    ReadOnlyObservableCollection<string> Notes { get; }

    /// <summary>
    /// Adds a note unless the same text is already shown.
    /// </summary>
    void Add(string note);

    /// <summary>
    /// Removes a note, if it is shown.
    /// </summary>
    void Remove(string note);
}