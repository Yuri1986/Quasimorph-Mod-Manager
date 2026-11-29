using QMM.Core.Trash.Models;
using QMM.Core.Trash.Services;
using QMM.Tests.Common.Trash.Services;

namespace QMM.Tests.Unit.Trash.WhenTrashing;

public class ForFailingSystemTrash : TrashTestBase
{
    [Test]
    public async Task MovesTheFolderToTheFallback_AndReportsWhereItWent()
    {
        var folder = CreateModFolder("Mod");
        var trash = new FakeSystemTrash("Recycle Bin", FileSystem, failure: "network drive");

        var result = await new TrashWithFallback([trash], Fallback, FileSystem)
            .MoveToTrashAsync(folder, CancellationToken.None);

        var expected = FallbackPath(DefaultStamp, "Mod");
        await Assert.That(result).IsEquivalentTo(
            new TrashResult(TrashDestination.FallbackFolder, expected, ["Recycle Bin: network drive"]));
        await Assert.That(FileSystem.Directory.Exists(folder)).IsFalse();
        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(expected, "data", "items.txt")))
            .IsEqualTo("items");
    }

    [Test]
    public async Task UsesTheFallback_WhenTheOsHasNoSystemTrash()
    {
        var folder = CreateModFolder("Mod");

        var result = await new TrashWithFallback([], Fallback, FileSystem)
            .MoveToTrashAsync(folder, CancellationToken.None);

        await Assert.That(result.Destination).IsEqualTo(TrashDestination.FallbackFolder);
    }
}