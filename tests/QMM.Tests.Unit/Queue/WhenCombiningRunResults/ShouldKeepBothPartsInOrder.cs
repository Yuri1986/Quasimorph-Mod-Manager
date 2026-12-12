using QMM.Core.Installation.Models;
using QMM.Core.Queue.Models;

namespace QMM.Tests.Unit.Queue.WhenCombiningRunResults;

public class ShouldKeepBothPartsInOrder
{
    private static readonly QueueRunResult Workshop = new(["W1"], [new InstallFailure("W2", "offline")], ["W3"], ["W warning"]);
    private static readonly QueueRunResult GitHub = new(["G1"], [new InstallFailure("G2", "no asset")], ["G3"], ["G warning"]);

    [Test]
    public async Task EachList_HoldsThisPartFirst_ThenTheNext()
    {
        var combined = Workshop.Combine(GitHub);

        await Assert.That(combined.Installed).IsEquivalentTo(["W1", "G1"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(combined.Failures)
            .IsEquivalentTo([new InstallFailure("W2", "offline"), new InstallFailure("G2", "no asset")], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(combined.Cancelled).IsEquivalentTo(["W3", "G3"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(combined.Warnings).IsEquivalentTo(["W warning", "G warning"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task WithAnEmptyPart_IsTheOtherPart()
    {
        var combined = QueueRunResult.Empty.Combine(GitHub);

        await Assert.That(combined.Installed).IsEquivalentTo(["G1"]);
        await Assert.That(combined.Failures).IsEquivalentTo([new InstallFailure("G2", "no asset")]);
        await Assert.That(combined.Cancelled).IsEquivalentTo(["G3"]);
        await Assert.That(combined.Warnings).IsEquivalentTo(["G warning"]);
    }
}