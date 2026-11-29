using QMM.App.Operations.Models;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Operations.WhenGuardingOperation;

public class ForValidSetup : GuardTestBase
{
    [Test]
    public async Task ProceedsWithoutADialog()
    {
        var decision = await Guard.EnsureAsync(Operation.DownloadQueue);

        await Assert.That(decision).IsEqualTo(GuardDecision.Proceed);
        await Assert.That(Dialogs.Shown).IsEmpty();
        await Assert.That(Logger.Collector.Count).IsEqualTo(0);
    }
}