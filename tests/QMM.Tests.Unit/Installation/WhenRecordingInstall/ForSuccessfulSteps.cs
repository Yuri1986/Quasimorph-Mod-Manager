using NSubstitute;

using QMM.Core.Installation.Models;

namespace QMM.Tests.Unit.Installation.WhenRecordingInstall;

/// <summary>
/// Without a failure every bookkeeping step runs once, and nothing is cancelled.
/// </summary>
public class ForSuccessfulSteps : InstallBookkeeperTestBase
{
    [Test]
    public async Task WithoutFailures_EachStepRuns_WithoutCancellation()
    {
        var result = await Bookkeeper.RecordAsync(ModsFolder, Entry, TargetFolderReason.New, ["Old"]);

        await Assert.That(result.Recorded).IsTrue();
        await Assert.That(result.ReplacedFolders).IsEquivalentTo(["Old"]);
        await Assert.That(result.AddedToLoadOrder).IsTrue();
        await Assert.That(result.Warnings).IsEmpty();
        await StateStore.Received(1).SetAsync(Entry, CancellationToken.None);
        await Trash.Received(1).MoveToTrashAsync(FileSystem.Path.Combine(ModsFolder, "Old"), CancellationToken.None);
        await StateStore.Received(1).RemoveAsync("Old", CancellationToken.None);
    }
}