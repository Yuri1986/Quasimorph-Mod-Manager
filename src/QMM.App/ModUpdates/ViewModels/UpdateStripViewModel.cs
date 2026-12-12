using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;

using QMM.App.ModUpdates.Abstractions;
using QMM.App.Threading.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.App.ModUpdates.ViewModels;

/// <summary>
/// <see cref="IUpdateStrip" /> for the download strip. Reports may come from any thread; the tiles change on the UI
/// thread. An updated item's tile goes away at once; a failed or cancelled one stays until the run ends. Register it
/// as a singleton (shared state: the tiles, filled by the update workflow and shown by the strip).
/// </summary>
public sealed class UpdateStripViewModel : ObservableObject, IUpdateStrip
{
    private readonly IUiDispatcher _dispatcher;

    public UpdateStripViewModel(IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;
    }

    /// <summary>
    /// The tiles, in the order the items were reported.
    /// </summary>
    public ObservableCollection<UpdateTileViewModel> Tiles { get; } = [];

    /// <summary>
    /// Whether any tile is shown, so the strip shows.
    /// </summary>
    public bool HasTiles => Tiles.Count > 0;

    /// <summary>
    /// The header's text: how many mods are left, and when the tiles go away.
    /// </summary>
    public string Summary => string.Create(
        CultureInfo.CurrentCulture,
        $"{Tiles.Count(tile => !tile.IsFailed && tile.Stage != ModUpdateItemStage.Cancelled)} left · hides when done");

    /// <inheritdoc />
    public void Report(ModUpdateItemProgress value)
    {
        ArgumentNullException.ThrowIfNull(value);
        _dispatcher.Post(() => Apply(value));
    }

    /// <inheritdoc />
    public void Clear() => _dispatcher.Post(() =>
    {
        Tiles.Clear();
        Changed();
    });

    private void Apply(ModUpdateItemProgress value)
    {
        var tile = Tiles.FirstOrDefault(existing => existing.Key == value.Key);
        if (value.Stage == ModUpdateItemStage.Updated)
        {
            if (tile is not null)
            {
                Tiles.Remove(tile);
            }
        }
        else
        {
            if (tile is null)
            {
                tile = new UpdateTileViewModel(value.Key, value.Kind == ModUpdateItemKind.GitHub);
                Tiles.Add(tile);
            }

            tile.Title = value.Title;
            tile.Stage = value.Stage;
            tile.Error = value.Error;
        }

        Changed();
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(HasTiles));
        OnPropertyChanged(nameof(Summary));
    }
}