namespace QMM.Core.Storage.Abstractions;

/// <summary>
/// Finds a file in a folder by name, ignoring case: mods made on Windows may ship <c>ModManifest.json</c>, which a
/// Linux file system tells apart from <c>modmanifest.json</c>.
/// </summary>
public interface ICaseInsensitiveFileFinder
{
    /// <summary>
    /// The path of <paramref name="fileName" /> in <paramref name="folder" /> (not its subfolders): the exact name when
    /// it exists, otherwise the first match ignoring case in ordinal order; <see langword="null" /> when there is none.
    /// </summary>
    string? Find(string folder, string fileName);
}