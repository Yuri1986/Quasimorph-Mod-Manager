using QMM.Core.Trash.Exceptions;

namespace QMM.Tests.Unit.Trash.WhenUsingFreedesktopTrash;

public class ForFailedMove : FreedesktopTrashTestBase
{
    [Test]
    public async Task ThrowsSystemTrash_AndRemovesTheTrashInfo()
    {
        var file = FileSystem.Path.Combine(ModsFolder, "notes.txt");
        FileSystem.File.WriteAllText(file, "notes");
        FileSystem.MoveFault = (_, _) => new IOException("Invalid cross-device link.");

        await Assert.That(() => Trash.MoveToTrashAsync(file, CancellationToken.None)).Throws<SystemTrashException>();

        await Assert.That(FileSystem.File.Exists(file)).IsTrue();
        await Assert.That(FileSystem.File.Exists(TrashInfo("notes.txt"))).IsFalse();
    }
}