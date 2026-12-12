using System.Collections.ObjectModel;
using System.ComponentModel;

using QMM.App.ModUpdates.ViewModels;

namespace QMM.App.ModUpdates.Abstractions;

/// <summary>
/// The update tiles of the download strip as the queue panel shows them: the tiles, whether there are any, and the
/// header's text. Raises <see cref="INotifyPropertyChanged.PropertyChanged" /> for <see cref="HasTiles" /> and
/// <see cref="Summary" /> on the UI thread.
/// </summary>
public interface IUpdateStripTiles : INotifyPropertyChanged
{
    /// <summary>
    /// The tiles, in the order the items were reported.
    /// </summary>
    ObservableCollection<UpdateTileViewModel> Tiles { get; }

    /// <summary>
    /// Whether any tile is shown, so the strip shows.
    /// </summary>
    bool HasTiles { get; }

    /// <summary>
    /// The header's text: how many mods are left, and when the tiles go away.
    /// </summary>
    string Summary { get; }
}