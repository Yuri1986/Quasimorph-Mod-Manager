using Microsoft.Extensions.Logging;

namespace QMM.Tests.Unit.Trash.WhenMovingToFallback;

/// <summary>
/// Across volumes the fallback copies, then deletes. A copy that fails part way removes the partial copy and leaves
/// the original whole, so "nothing changed" holds.
/// </summary>
public class ForFailedCopy : TrashTestBase
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RemovesThePartialCopy_AndKeepsTheOriginal(bool deniedAccess)
    {
        var folder = CreateModFolder("Mod");
        FileSystem.DirectoryMoveFault = (_, _) => new IOException("Not the same device.");
        var copies = 0;
        FileSystem.BeforeCopy = (_, _) =>
        {
            if (++copies == 2)
            {
                throw deniedAccess ? new UnauthorizedAccessException("Access denied.") : new IOException("The disk is full.");
            }
        };

        if (deniedAccess)
        {
            await Assert.That(() => Fallback.MoveToFallbackAsync(folder, CancellationToken.None)).Throws<UnauthorizedAccessException>();
        }
        else
        {
            await Assert.That(() => Fallback.MoveToFallbackAsync(folder, CancellationToken.None)).Throws<IOException>();
        }

        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(folder, "modmanifest.json"))).IsEqualTo("{}");
        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(folder, "data", "items.txt"))).IsEqualTo("items");
        await Assert.That(FileSystem.Directory.Exists(FallbackPath(DefaultStamp))).IsFalse();
    }

    [Test]
    public async Task StillReportsTheCopyFailure_WhenThePartialCopyCannotBeRemoved()
    {
        var folder = CreateModFolder("Mod");
        FileSystem.DirectoryMoveFault = (_, _) => new IOException("Not the same device.");
        FileSystem.DirectoryDeleteFault = _ => new IOException("The folder is in use.");
        FileSystem.BeforeCopy = (_, _) => throw new IOException("The disk is full.");

        var exception = await Assert.That(() => Fallback.MoveToFallbackAsync(folder, CancellationToken.None))
            .Throws<IOException>();

        await Assert.That(exception!.Message).IsEqualTo("The disk is full.");
        await Assert.That(FallbackLogger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }
}