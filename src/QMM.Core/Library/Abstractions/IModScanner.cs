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
    /// empty list (the settings guard reports it).
    /// </summary>
    Task<IReadOnlyList<InstalledMod>> ScanAsync(string modsFolder, CancellationToken cancellationToken = default);
}