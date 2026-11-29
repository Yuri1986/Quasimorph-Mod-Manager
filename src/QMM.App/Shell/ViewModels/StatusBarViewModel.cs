using System.Collections.ObjectModel;

using QMM.App.Shell.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The status bar at the bottom of the main window.
/// </summary>
public sealed class StatusBarViewModel(IStatusNotes notes)
{
    /// <summary>
    /// The notes shown, oldest first.
    /// </summary>
    public ReadOnlyObservableCollection<string> Notes => notes.Notes;
}