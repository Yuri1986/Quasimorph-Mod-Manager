using QMM.Core.Trash.Models;
using QMM.Core.Trash.Services;
using QMM.Tests.Common.Trash.Services;

namespace QMM.Tests.Unit.Trash.WhenTrashing;

public class ForWorkingSystemTrash : TrashTestBase
{
    [Test]
    public async Task UsesTheFirstSystemTrash_AndReportsSystemTrash()
    {
        var folder = CreateModFolder("Mod");
        var first = new FakeSystemTrash("first", FileSystem);
        var second = new FakeSystemTrash("second", FileSystem);

        var result = await new TrashWithFallback([first, second], Fallback, FileSystem, TrashLogger)
            .MoveToTrashAsync(folder, CancellationToken.None);

        await Assert.That(result.Destination).IsEqualTo(TrashDestination.SystemTrash);
        await Assert.That(result.FallbackPath).IsNull();
        await Assert.That(result.SystemTrashFailures).IsEmpty();
        await Assert.That(first.Calls).IsEquivalentTo([folder]);
        await Assert.That(second.Calls).IsEmpty();
        await Assert.That(FileSystem.Directory.Exists(Paths.TrashFolder)).IsFalse();
    }

    [Test]
    public async Task TriesTheNextSystemTrash_WhenOneFails()
    {
        var folder = CreateModFolder("Mod");
        var first = new FakeSystemTrash("gio trash", FileSystem, failure: "gio isn't available");
        var second = new FakeSystemTrash("freedesktop trash", FileSystem);

        var result = await new TrashWithFallback([first, second], Fallback, FileSystem, TrashLogger)
            .MoveToTrashAsync(folder, CancellationToken.None);

        await Assert.That(result.Destination).IsEqualTo(TrashDestination.SystemTrash);
        await Assert.That(result.SystemTrashFailures).IsEquivalentTo(["gio trash: gio isn't available"]);
        await Assert.That(second.Calls).IsEquivalentTo([folder]);
    }
}