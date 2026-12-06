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

    [Test]
    public async Task WithoutXdgDataHomeOrHomeFolder_ThrowsSystemTrash_AndLeavesTheItem()
    {
        Environment.WithVariable("XDG_DATA_HOME", "relative/data");
        var folder = CreateModFolder("Mod");

        var exception = await Assert.That(() => Trash.MoveToTrashAsync(folder, CancellationToken.None))
            .Throws<SystemTrashException>();

        await Assert.That(exception!.Message).IsEqualTo("The home folder is unknown.");
        await Assert.That(FileSystem.Directory.Exists(folder)).IsTrue();
    }
}