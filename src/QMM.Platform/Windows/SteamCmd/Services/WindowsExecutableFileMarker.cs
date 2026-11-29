using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Platform.Windows.SteamCmd.Services;

/// <summary>
/// <see cref="IExecutableFileMarker" /> on Windows, which runs a file by its extension: there is no mode to set, so
/// only the file's existence is checked.
/// </summary>
public sealed class WindowsExecutableFileMarker : IExecutableFileMarker
{
    /// <inheritdoc />
    public void MarkExecutable(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The file to mark as executable doesn't exist.", path);
        }
    }
}