using System.Collections.ObjectModel;

using QMM.App.ModUpdates.ViewModels;
using QMM.App.Shell.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The status bar at the bottom of the main window: problem notes, and the current mod update step.
/// </summary>
public sealed class StatusBarViewModel(IStatusNotes notes, ModUpdatesViewModel modUpdates)
{
    /// <summary>
    /// The notes shown, oldest first.
    /// </summary>
    public ReadOnlyObservableCollection<string> Notes => notes.Notes;

    /// <summary>
    /// The mod update commands, whose current step shows on the right.
    /// </summary>
    public ModUpdatesViewModel ModUpdates { get; } = modUpdates;
}