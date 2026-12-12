namespace QMM.Tests.Unit.Trash.WhenMovingToFallback;

/// <summary>
/// The fallback's copy runs off the caller's (UI) thread: the call returns while the copy still runs.
/// </summary>
public class ShouldNotBlockTheCaller : TrashTestBase
{
    [Test]
    public async Task WhileItCopies()
    {
        var folder = CreateModFolder("Mod");
        FileSystem.DirectoryMoveFault = (_, _) => new IOException("Not the same device.");
        using var gate = new ManualResetEventSlim();
        FileSystem.BeforeCopy = (_, _) => gate.Wait(TimeSpan.FromSeconds(10));

        var moving = Fallback.MoveToFallbackAsync(folder, CancellationToken.None);
        var completedWhenReturned = moving.IsCompleted;
        gate.Set();
        var newPath = (await moving).Path;

        await Assert.That(completedWhenReturned).IsFalse();
        await Assert.That(newPath).IsEqualTo(FallbackPath(DefaultStamp, "Mod"));
    }
}