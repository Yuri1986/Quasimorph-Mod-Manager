using System.Runtime.Versioning;

using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Platform.Linux.SteamCmd.Services;

/// <summary>
/// <see cref="IExecutableFileMarker" /> on Linux: adds the owner's execute bit, and the group's and others' wherever
/// they can read the file, like <c>chmod +x</c>.
/// </summary>
[UnsupportedOSPlatform("windows")]
public sealed class LinuxExecutableFileMarker : IExecutableFileMarker
{
    /// <inheritdoc />
    public void MarkExecutable(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var mode = File.GetUnixFileMode(path);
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