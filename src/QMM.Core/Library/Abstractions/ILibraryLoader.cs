using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Scans the library: the mods folder from the current settings, the game's load order and the problems among them.
/// </summary>
public interface ILibraryLoader
{
    /// <summary>
    /// Scans the mods folder the settings point to and reads the game's load order. An unset or missing mods folder
    /// gives <see cref="LibrarySnapshot.Empty" /> (the settings guard explains it); an unreadable load order gives a
    /// snapshot without one.
    /// </summary>
    Task<LibrarySnapshot> LoadAsync(CancellationToken cancellationToken = default);
}