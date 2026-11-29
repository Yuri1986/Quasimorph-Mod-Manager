using System.Runtime.Versioning;

using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Platform.Linux.SteamCmd.Services;

/// <summary>
/// <see cref="IExecutableFileMarker" /> on Linux: adds the execute bit wherever the file is readable, like
/// <c>chmod +x</c>.
/// </summary>
[UnsupportedOSPlatform("windows")]
public sealed class LinuxExecutableFileMarker : IExecutableFileMarker
{
    /// <inheritdoc />
    public void MarkExecutable(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var mode = File.GetUnixFileMode(path);
        if ((mode & UnixFileMode.UserRead) != 0)
        {
            mode |= UnixFileMode.UserExecute;
        }

        if ((mode & UnixFileMode.GroupRead) != 0)
        {
            mode |= UnixFileMode.GroupExecute;
        }

        if ((mode & UnixFileMode.OtherRead) != 0)
        {
            mode |= UnixFileMode.OtherExecute;
        }

        File.SetUnixFileMode(path, mode | UnixFileMode.UserExecute);
    }
}