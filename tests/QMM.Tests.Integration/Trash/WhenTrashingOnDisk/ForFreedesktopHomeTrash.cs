using QMM.Core.Trash.Models;
using QMM.Platform.Linux.Host.Services;
using QMM.Platform.Linux.Trash.Services;
using QMM.Tests.Common.Host.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Integration.Trash.WhenTrashingOnDisk;

public class ForFreedesktopHomeTrash : OnDiskTrashTestBase
{
    [Test]
    public async Task MovesTheFolder_AndWritesTheTrashInfo_InXdgDataHome()
    {
        Skip.When(OperatingSystem.IsWindows(), "The freedesktop trash is for POSIX paths.");
        var dataHome = Path.Combine(Root, "data");
        var environment = new FakeSystemEnvironment().WithVariable("XDG_DATA_HOME", dataHome);
        var folder = CreateModFolder("Mod");

        var result = await Trash(new FreedesktopHomeTrash(FileSystem, new XdgDirectories(environment), new FakeClock()))
            .MoveToTrashAsync(folder, CancellationToken.None);

        await Assert.That(result.Destination).IsEqualTo(TrashDestination.SystemTrash);
        await Assert.That(File.Exists(Path.Combine(dataHome, "Trash", "files", "Mod", "data", "items.txt"))).IsTrue();
        await Assert.That(File.ReadAllText(Path.Combine(dataHome, "Trash", "info", "Mod.trashinfo")))
            .Contains("Path=" + folder.Replace(" ", "%20", StringComparison.Ordinal) + "\n");
    }
}