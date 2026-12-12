namespace QMM.Tests.Unit.Trash.WhenMovingToFallback;

public class ForFile : TrashTestBase
{
    [Test]
    public async Task MovesIt()
    {
        var file = FileSystem.Path.Combine(ModsFolder, "notes.txt");
        FileSystem.File.WriteAllText(file, "notes");

        var newPath = (await Fallback.MoveToFallbackAsync(file, CancellationToken.None)).Path;

        await Assert.That(FileSystem.File.ReadAllText(newPath)).IsEqualTo("notes");
        await Assert.That(FileSystem.File.Exists(file)).IsFalse();
    }

    [Test]
    public async Task CopiesThenDeletes_WhenTheMoveFails()
    {
        // A move to another volume throws IOException; a copy still works there.
        var file = FileSystem.Path.Combine(ModsFolder, "notes.txt");
        FileSystem.File.WriteAllText(file, "notes");
        FileSystem.MoveFault = (_, _) => new IOException("Not the same device.");

        var newPath = (await Fallback.MoveToFallbackAsync(file, CancellationToken.None)).Path;

        await Assert.That(FileSystem.File.ReadAllText(newPath)).IsEqualTo("notes");
        await Assert.That(FileSystem.File.Exists(file)).IsFalse();
    }

    [Test]
    public async Task ThrowsFileNotFound_WhenItIsMissing()
    {
        await Assert.That(() => Fallback.MoveToFallbackAsync(FileSystem.Path.Combine(ModsFolder, "missing.txt"), CancellationToken.None))
            .Throws<FileNotFoundException>();
    }
}