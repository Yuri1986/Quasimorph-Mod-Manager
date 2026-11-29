using System.IO.Abstractions;

using NSubstitute;

using QMM.Platform.Shared.GameDetection.Services;

namespace QMM.Tests.Unit.GameDetection.WhenEnumeratingDrives;

public class ShouldReturnReadyFixedDrives
{
    [Test]
    public async Task SkipsRemovableNetworkAndNotReadyDrives()
    {
        var fileSystem = Substitute.For<IFileSystem>();
        var drives = new[]
        {
            Drive(fileSystem, "fixed-1", DriveType.Fixed, ready: true),
            Drive(fileSystem, "usb", DriveType.Removable, ready: true),
            Drive(fileSystem, "fixed-offline", DriveType.Fixed, ready: false),
            Drive(fileSystem, "network", DriveType.Network, ready: true),
            Drive(fileSystem, "fixed-2", DriveType.Fixed, ready: true),
        };
        fileSystem.DriveInfo.GetDrives().Returns(drives);

        var roots = new FixedDriveEnumerator(fileSystem).GetFixedDriveRoots();

        await Assert.That(roots).IsEquivalentTo(["fixed-1", "fixed-2"]);
    }

    private static IDriveInfo Drive(IFileSystem fileSystem, string root, DriveType type, bool ready)
    {
        var directory = Substitute.For<IDirectoryInfo>();
        directory.FullName.Returns(root);
        var drive = Substitute.For<IDriveInfo>();
        drive.FileSystem.Returns(fileSystem);
        drive.DriveType.Returns(type);
        drive.IsReady.Returns(ready);
        drive.RootDirectory.Returns(directory);
        return drive;
    }
}