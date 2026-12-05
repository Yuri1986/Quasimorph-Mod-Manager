using QMM.Core.ModUpdates.Models;

namespace QMM.App.ModUpdates.Abstractions;

/// <summary>
/// The update tiles of the download strip: each reported item shows as a tile until it is updated; <see cref="Clear" />
/// removes the rest when the run ends.
/// </summary>
public interface IUpdateStrip : IProgress<ModUpdateItemProgress>
{
    /// <summary>
    /// Removes every tile (the run is over; its failures are reported in a dialog).
    /// </summary>
    void Clear();
}