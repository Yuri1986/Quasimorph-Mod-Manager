using Microsoft.Extensions.Logging;

namespace QMM.Tests.Unit.Trash.WhenMovingToFallback;

/// <summary>
/// Across volumes the fallback copies, then deletes. Once the copy is complete the item counts as trashed: an original
/// that can't be deleted (fully) is reported as a warning, not as a failed move.
/// </summary>
public class ForFailedDelete : TrashTestBase
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AFolder_CountsAsMoved_WithAWarningNamingWhatIsLeft(bool deniedAccess)
    {
        var folder = CreateModFolder("Mod");
        FileSystem.DirectoryMoveFault = (_, _) => new IOException("Not the same device.");
        FileSystem.DirectoryDeleteFault = path => path == folder
            ? deniedAccess ? new UnauthorizedAccessException("Access denied.") : new IOException("A file is in use.")
            : null;

        var moved = await Fallback.MoveToFallbackAsync(folder, CancellationToken.None);

        await Assert.That(moved.Path).IsEqualTo(FallbackPath(DefaultStamp, "Mod"));
        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(moved.Path, "data", "items.txt"))).IsEqualTo("items");
        await Assert.That(moved.Warning).IsNotNull();
        await Assert.That(moved.Warning!).Contains(folder);
        await Assert.That(moved.Warning!).Contains(moved.Path);
        await Assert.That(moved.Warning!).Contains(deniedAccess ? "Access denied." : "A file is in use.");
        await Assert.That(FallbackLogger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task AFile_CountsAsMoved_WithAWarningNamingWhatIsLeft()
    {
        var file = FileSystem.Path.Combine(ModsFolder, "notes.txt");
        FileSystem.File.WriteAllText(file, "notes");
        FileSystem.MoveFault = (_, _) => new IOException("Not the same device.");
        FileSystem.DeleteFault = path => path == file ? new IOException("The file is in use.") : null;

        var moved = await Fallback.MoveToFallbackAsync(file, CancellationToken.None);

        await Assert.That(FileSystem.File.ReadAllText(moved.Path)).IsEqualTo("notes");
        await Assert.That(moved.Warning!).Contains(file);
        await Assert.That(FallbackLogger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task AWholeMove_HasNoWarning()
    {
        var moved = await Fallback.MoveToFallbackAsync(CreateModFolder("Mod"), CancellationToken.None);

        await Assert.That(moved.Warning).IsNull();
    }
}