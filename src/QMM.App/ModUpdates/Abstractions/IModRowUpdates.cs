using System.ComponentModel;

using QMM.Core.Library.Models;

namespace QMM.App.ModUpdates.Abstractions;

/// <summary>
/// The mod update commands the library's rows and selection bars run, and whether one is running (raised through
/// <see cref="INotifyPropertyChanged.PropertyChanged" /> for <see cref="IsBusy" />, on the UI thread).
/// </summary>
public interface IModRowUpdates : INotifyPropertyChanged
{
    /// <summary>
    /// Whether an update command is running; a new one is ignored meanwhile.
    /// </summary>
    bool IsBusy { get; }

    /// <summary>
    /// A library row's Update.
    /// </summary>
    Task UpdateAsync(InstalledMod mod);

    /// <summary>
    /// A library row's Sync.
    /// </summary>
    Task SyncAsync(InstalledMod mod);

    /// <summary>
    /// The library's Sync for the selected rows: the mods are synced together.
    /// </summary>
    Task SyncAsync(IReadOnlyList<InstalledMod> mods);
}