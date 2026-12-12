namespace QMM.Tests.Unit.Trash.WhenMovingToFallback;

public class ForFolder : TrashTestBase
{
    [Test]
    public async Task MovesItIntoAUtcTimestampFolder()
    {
        var folder = CreateModFolder("3291766133 Better Mod");

        var newPath = (await Fallback.MoveToFallbackAsync(folder, CancellationToken.None)).Path;

        await Assert.That(newPath).IsEqualTo(FallbackPath(DefaultStamp, "3291766133 Better Mod"));
        await Assert.That(FileSystem.File.Exists(FileSystem.Path.Combine(newPath, "modmanifest.json"))).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(folder)).IsFalse();
    }

    [Test]
    public async Task UsesANewTimestampFolder_WhenTheSameMillisecondIsTaken()
    {
        var first = (await Fallback.MoveToFallbackAsync(CreateModFolder("Mod"), CancellationToken.None)).Path;
        var second = (await Fallback.MoveToFallbackAsync(CreateModFolder("Mod"), CancellationToken.None)).Path;

        await Assert.That(first).IsEqualTo(FallbackPath(DefaultStamp, "Mod"));
        await Assert.That(second).IsEqualTo(FallbackPath(DefaultStamp + "-2", "Mod"));
    }

    [Test]
    public async Task AcceptsATrailingSeparator()
    {
        var folder = CreateModFolder("Mod");

        var newPath = (await Fallback.MoveToFallbackAsync(folder + FileSystem.Path.DirectorySeparatorChar, CancellationToken.None)).Path;

        await Assert.That(newPath).IsEqualTo(FallbackPath(DefaultStamp, "Mod"));
    }

    [Test]
    public async Task CopiesThenDeletes_AcrossVolumes()
    {
        var folder = CreateModFolder("Mod");
        FileSystem.DirectoryMoveFault = (_, _) => new IOException("Not the same device.");

        var newPath = (await Fallback.MoveToFallbackAsync(folder, CancellationToken.None)).Path;

        await Assert.That(newPath).IsEqualTo(FallbackPath(DefaultStamp, "Mod"));
        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(newPath, "data", "items.txt"))).IsEqualTo("items");
        await Assert.That(FileSystem.Directory.Exists(folder)).IsFalse();
    }
}