using System.Runtime.Versioning;

using QMM.Platform.Linux.SteamCmd.Services;
using QMM.Tests.Common.Storage.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Unit.SteamCmd.WhenMarkingFileExecutable;

[ExcludeOn(OS.Windows)]
[UnsupportedOSPlatform("windows")]
public class ForLinux
{
    public const UnixFileMode ReadWrite = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _file;

    public ForLinux()
    {
        _file = _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "steamcmd", "steamcmd.sh");
        _fileSystem.Directory.CreateDirectory(_fileSystem.Path.GetDirectoryName(_file)!);
        _fileSystem.File.WriteAllText(_file, "#!/bin/sh");
    }

    [Test]
    [Arguments(ReadWrite, ReadWrite | UnixFileMode.UserExecute)]
    [Arguments(
        ReadWrite | UnixFileMode.GroupRead,
        ReadWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute)]
    [Arguments(
        ReadWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead,
        ReadWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
            | UnixFileMode.OtherRead | UnixFileMode.OtherExecute)]
    public async Task ExecuteIsAddedWhereReadIs_LikeChmodPlusX(UnixFileMode before, UnixFileMode after)
    {
        _fileSystem.File.SetUnixFileMode(_file, before);

        new LinuxExecutableFileMarker(_fileSystem).MarkExecutable(_file);

        await Assert.That(_fileSystem.File.GetUnixFileMode(_file)).IsEqualTo(after);
    }
}