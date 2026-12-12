using QMM.Core.Trash.Services;
using QMM.Tests.Common.Trash.Services;

namespace QMM.Tests.Unit.Trash.WhenTrashing;

public class ForMissingItem : TrashTestBase
{
    [Test]
    public async Task ThrowsFileNotFound_WithoutCallingAnyTrash()
    {
        var trash = new FakeSystemTrash("Recycle Bin", FileSystem);

        await Assert.That(() => new TrashWithFallback([trash], Fallback, FileSystem, TrashLogger)
                .MoveToTrashAsync(FileSystem.Path.Combine(ModsFolder, "Gone"), CancellationToken.None))
            .Throws<FileNotFoundException>();

        await Assert.That(trash.Calls).IsEmpty();
    }
}