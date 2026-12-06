using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Reads the mods folder into a list of installed mods.
/// </summary>
public interface IModScanner
{
    /// <summary>
    /// Returns one entry per folder directly under <paramref name="modsFolder" />, sorted by folder name, skipping
    /// QMM's own leftovers (<c>*.qmm-tmp</c>, <c>*.qmm-old</c>). Files are ignored. A missing mods folder gives an
    /// empty list (the settings guard reports it). A <c>state.json</c> written by a newer QMM is logged and ignored
    /// (left untouched), so sources are detected from folder names.
    /// </summary>
    Task<IReadOnlyList<InstalledMod>> ScanAsync(string modsFolder, CancellationToken cancellationToken = default);
}