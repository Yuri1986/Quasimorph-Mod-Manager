using NSubstitute;

using QMM.Core.Queue.Models;

namespace QMM.Tests.Unit.Queue.WhenAddingCollection;

public class ForSteamWarning : AddToQueueWorkflowTestBase
{
    [Test]
    public async Task TheExpandersWarning_IsPartOfTheNotice_AndTheIdsAreStillQueued()
    {
        Expander.ExpandAsync(Arg.Any<IReadOnlyList<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new WorkshopCollectionExpansion([1], [], "Steam is offline."));

        var notice = (await Workflow.AddInputsAsync([Input(1)])).Notice;

        await Assert.That(QueuedIds).IsEquivalentTo([1UL]);
        await Assert.That(notice).IsEqualTo("Added 1 to the queue: Mod 1. Steam is offline.");
    }
}