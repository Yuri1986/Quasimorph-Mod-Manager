using System.IO.Abstractions;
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
    private readonly IFileSystem _fileSystem;

    public LinuxExecutableFileMarker(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public void MarkExecutable(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var mode = _fileSystem.File.GetUnixFileMode(path);
        if ((mode & UnixFileMode.GroupRead) != 0)
        {
            mode |= UnixFileMode.GroupExecute;
        }

        if ((mode & UnixFileMode.OtherRead) != 0)
        {
            mode |= UnixFileMode.OtherExecute;
        }

        _fileSystem.File.SetUnixFileMode(path, mode | UnixFileMode.UserExecute);
    }
}