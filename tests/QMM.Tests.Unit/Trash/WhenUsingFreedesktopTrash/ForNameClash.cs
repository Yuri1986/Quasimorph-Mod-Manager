namespace QMM.Tests.Unit.Trash.WhenUsingFreedesktopTrash;

public class ForNameClash : FreedesktopTrashTestBase
{
    [Test]
    public async Task AppendsANumber_ToTheFileAndTheInfo()
    {
        await Trash.MoveToTrashAsync(CreateModFolder("Mod"), CancellationToken.None);
        await Trash.MoveToTrashAsync(CreateModFolder("Mod"), CancellationToken.None);

        await Assert.That(FileSystem.Directory.Exists(TrashFiles("Mod"))).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(TrashFiles("Mod.2"))).IsTrue();
        await Assert.That(FileSystem.File.Exists(TrashInfo("Mod.2"))).IsTrue();
    }

    [Test]
    public async Task SkipsANameTakenInFiles_EvenWithoutInfo()
    {
        FileSystem.Directory.CreateDirectory(TrashFiles("Mod"));

        await Trash.MoveToTrashAsync(CreateModFolder("Mod"), CancellationToken.None);

        await Assert.That(FileSystem.File.Exists(TrashInfo("Mod"))).IsFalse();
        await Assert.That(FileSystem.File.Exists(TrashInfo("Mod.2"))).IsTrue();
    }
}