using NSubstitute;

using QMM.Core.Time.Abstractions;
using QMM.Platform.Linux.Host.Services;
using QMM.Platform.Linux.Trash.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Trash.WhenUsingFreedesktopTrash;

/// <summary>
/// The info file and the move run off the caller's (UI) thread: the call returns while they still run.
/// </summary>
public class ShouldNotBlockTheCaller : FreedesktopTrashTestBase
{
    [Test]
    public async Task WhileItMovesTheItem()
    {
        var folder = CreateModFolder("Mod");
        using var gate = new ManualResetEventSlim();
        var clock = Substitute.For<IClock>();
        clock.UtcNow.Returns(_ =>
        {
            gate.Wait(TimeSpan.FromSeconds(10));
            return FakeClock.DefaultStart;
        });

        var moving = new FreedesktopHomeTrash(FileSystem, new XdgDirectories(Environment), clock).MoveToTrashAsync(folder, CancellationToken.None);
        var completedWhenReturned = moving.IsCompleted;
        gate.Set();
        await moving;

        await Assert.That(completedWhenReturned).IsFalse();
        await Assert.That(FileSystem.Directory.Exists(TrashFiles("Mod"))).IsTrue();
        await Assert.That(FileSystem.Directory.Exists(folder)).IsFalse();
    }
}