using QMM.Core.ModLists.Exceptions;
using QMM.Core.ModLists.Models;

namespace QMM.Core.ModLists.Abstractions;

/// <summary>
/// Exports a mod list to a file and imports one (spec "Mod lists").
/// </summary>
public interface IModListFiles
{
    /// <summary>
    /// Writes <paramref name="list" /> to <paramref name="path" />, replacing the file.
    /// </summary>
    /// <exception cref="ModListFileException">The file can't be written.</exception>
    Task ExportAsync(string path, ModList list, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the list in <paramref name="path" />. The file is never changed or moved.
    /// </summary>
    /// <exception cref="ModListFileException">The file can't be read or isn't a QMM mod list.</exception>
    Task<ModList> ImportAsync(string path, CancellationToken cancellationToken = default);
}