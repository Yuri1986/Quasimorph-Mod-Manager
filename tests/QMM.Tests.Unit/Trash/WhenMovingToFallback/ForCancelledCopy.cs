using Microsoft.Extensions.Logging;

namespace QMM.Tests.Unit.Trash.WhenMovingToFallback;

/// <summary>
/// Across volumes the fallback copies, then deletes. A cancel during the copy removes the partial copy and leaves the
/// original whole.
/// </summary>
public class ForCancelledCopy : TrashTestBase
{
    [Test]
    public async Task RemovesThePartialCopy_AndKeepsTheOriginal()
    {
        var folder = CreateModFolder("Mod");
        FileSystem.DirectoryMoveFault = (_, _) => new IOException("Not the same device.");
        using var cancellation = new CancellationTokenSource();
        var copies = 0;
        FileSystem.BeforeCopy = (_, _) =>
        {
            if (++copies == 1)
            {
                cancellation.Cancel();
            }
        };

        await Assert.That(() => Fallback.MoveToFallbackAsync(folder, cancellation.Token))
            .Throws<OperationCanceledException>();

        await Assert.That(copies).IsEqualTo(1);
        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(folder, "modmanifest.json"))).IsEqualTo("{}");
        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(folder, "data", "items.txt"))).IsEqualTo("items");
        await Assert.That(FileSystem.Directory.Exists(FallbackPath(DefaultStamp))).IsFalse();
    }

    [Test]
    public async Task StillReportsTheCancellation_WhenThePartialCopyCannotBeRemoved()
    {
        var folder = CreateModFolder("Mod");
        FileSystem.DirectoryMoveFault = (_, _) => new IOException("Not the same device.");
        FileSystem.DirectoryDeleteFault = _ => new IOException("The folder is in use.");
        using var cancellation = new CancellationTokenSource();
        FileSystem.BeforeCopy = (_, _) => cancellation.Cancel();

        await Assert.That(() => Fallback.MoveToFallbackAsync(folder, cancellation.Token))
            .Throws<OperationCanceledException>();

        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(folder, "modmanifest.json"))).IsEqualTo("{}");
        await Assert.That(FallbackLogger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(FallbackLogger.LatestRecord.Exception).IsTypeOf<IOException>();
    }

    [Test]
    public async Task CopiesThenDeletes_WhenNotCancelled()
    {
        var folder = CreateModFolder("Mod");
        FileSystem.DirectoryMoveFault = (_, _) => new IOException("Not the same device.");

        var newPath = await Fallback.MoveToFallbackAsync(folder, CancellationToken.None);

        await Assert.That(newPath).IsEqualTo(FallbackPath(DefaultStamp, "Mod"));
        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(newPath, "data", "items.txt"))).IsEqualTo("items");
        await Assert.That(FileSystem.Directory.Exists(folder)).IsFalse();
    }
}