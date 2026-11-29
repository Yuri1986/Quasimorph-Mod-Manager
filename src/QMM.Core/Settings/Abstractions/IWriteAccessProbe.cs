namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// Finds out whether QMM can create files in a folder.
/// </summary>
public interface IWriteAccessProbe
{
    /// <summary>
    /// Returns whether a file can be created (and deleted again) in the existing <paramref name="folder" />.
    /// </summary>
    bool CanWrite(string folder);
}