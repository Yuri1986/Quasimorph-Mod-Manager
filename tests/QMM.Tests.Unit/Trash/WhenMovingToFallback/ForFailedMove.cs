namespace QMM.Tests.Unit.Trash.WhenMovingToFallback;

/// <summary>
/// A move that fails without leaving anything at the target (access denied) removes the timestamp folder it made, so
/// failed attempts leave no empty folders behind.
/// </summary>
public class ForFailedMove : TrashTestBase
{
    [Test]
    public async Task AFolder_LeavesNoEmptyTimestampFolder()
    {
        var folder = CreateModFolder("Mod");
        FileSystem.DirectoryMoveFault = (_, _) => new UnauthorizedAccessException("Access denied.");

        await Assert.That(() => Fallback.MoveToFallbackAsync(folder, CancellationToken.None)).Throws<UnauthorizedAccessException>();

        await Assert.That(FileSystem.Directory.Exists(FallbackPath(DefaultStamp))).IsFalse();
        await Assert.That(FileSystem.Directory.Exists(folder)).IsTrue();
    }

    [Test]
    public async Task AFile_LeavesNoEmptyTimestampFolder()
    {
        var file = FileSystem.Path.Combine(ModsFolder, "notes.txt");
        FileSystem.File.WriteAllText(file, "notes");
        FileSystem.MoveFault = (_, _) => new UnauthorizedAccessException("Access denied.");

        await Assert.That(() => Fallback.MoveToFallbackAsync(file, CancellationToken.None)).Throws<UnauthorizedAccessException>();

        await Assert.That(FileSystem.Directory.Exists(FallbackPath(DefaultStamp))).IsFalse();
        await Assert.That(FileSystem.File.ReadAllText(file)).IsEqualTo("notes");
    }
}