using QMM.Core.Trash.Models;
using QMM.Tests.Common.Trash.Services;

namespace QMM.Tests.Integration.Trash.WhenTrashingOnDisk;

public class ForFailingSystemTrash : OnDiskTrashTestBase
{
    [Test]
    public async Task MovesTheFolderToAppDataTrash_OnTheRealFileSystem()
    {
        var folder = CreateModFolder("Mod");
        var failing = new FakeSystemTrash("Recycle Bin", FileSystem, failure: "no Recycle Bin on this drive");

        var result = await Trash(failing).MoveToTrashAsync(folder, CancellationToken.None);

        await Assert.That(result.Destination).IsEqualTo(TrashDestination.FallbackFolder);
        await Assert.That(result.FallbackPath!).StartsWith(Paths.TrashFolder);
        await Assert.That(File.ReadAllText(Path.Combine(result.FallbackPath!, "data", "items.txt"))).IsEqualTo("items");
        await Assert.That(Directory.Exists(folder)).IsFalse();
    }
}