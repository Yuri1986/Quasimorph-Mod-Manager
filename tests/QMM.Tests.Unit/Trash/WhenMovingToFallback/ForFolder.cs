namespace QMM.Tests.Unit.Trash.WhenMovingToFallback;

public class ForFolder : TrashTestBase
{
    [Test]
    public async Task MovesItIntoAUtcTimestampFolder()
    {
        var folder = CreateModFolder("3291766133 Better Mod");

        var newPath = Fallback.MoveToFallback(folder);

        await Assert.That(newPath).IsEqualTo(FallbackPath(DefaultStamp, "3291766133 Better Mod"));
        await Assert.That(FileSystem.File.Exists(FileSystem.Path.Combine(newPath, "modmanifest.json"))).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(folder)).IsFalse();
    }

    [Test]
    public async Task UsesANewTimestampFolder_WhenTheSameMillisecondIsTaken()
    {
        var first = Fallback.MoveToFallback(CreateModFolder("Mod"));
        var second = Fallback.MoveToFallback(CreateModFolder("Mod"));

        await Assert.That(first).IsEqualTo(FallbackPath(DefaultStamp, "Mod"));
        await Assert.That(second).IsEqualTo(FallbackPath(DefaultStamp + "-2", "Mod"));
    }

    [Test]
    public async Task AcceptsATrailingSeparator()
    {
        var folder = CreateModFolder("Mod");

        var newPath = Fallback.MoveToFallback(folder + FileSystem.Path.DirectorySeparatorChar);

        await Assert.That(newPath).IsEqualTo(FallbackPath(DefaultStamp, "Mod"));
    }
}