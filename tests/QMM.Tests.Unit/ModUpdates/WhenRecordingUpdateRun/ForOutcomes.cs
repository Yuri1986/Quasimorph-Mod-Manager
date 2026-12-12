using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Installation.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.ModUpdates.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenRecordingUpdateRun;

public class ForOutcomes
{
    private static readonly ModUpdateItem Item = new("workshop:1", "Mod", ModUpdateItemKind.Workshop);

    private readonly RecordingItemProgress _items = new();
    private readonly FakeLogger _log = new();
    private readonly ModUpdateRunState _run;

    public ForOutcomes()
    {
        _run = new ModUpdateRunState(_items, _log);
    }

    [Test]
    public async Task AnInstalledItem_IsUpdated_ReportedAndLogged()
    {
        _run.Record(Item, InstallOutcomeStatus.Installed, null, ["a warning"]);

        var result = _run.ToResult();
        await Assert.That(result.Updated).IsEquivalentTo(["Mod"]);
        await Assert.That(result.Warnings).IsEquivalentTo(["a warning"]);
        await Assert.That(_items.StagesOf(Item.Key)).IsEquivalentTo([ModUpdateItemStage.Updated]);
        await Assert.That(_log.LatestRecord.Message).IsEqualTo("Updated Mod");
    }

    [Test]
    public async Task ACancelledItem_IsCancelled()
    {
        _run.Record(Item, InstallOutcomeStatus.Cancelled, null, []);

        await Assert.That(_run.ToResult().Cancelled).IsEquivalentTo(["Mod"]);
        await Assert.That(_items.StagesOf(Item.Key)).IsEquivalentTo([ModUpdateItemStage.Cancelled]);
    }

    [Test]
    public async Task AFailedInstall_IsAFailureWithItsError_LoggedOnlyForDiagnosis()
    {
        _run.Record(Item, InstallOutcomeStatus.Failed, "broken", []);

        await Assert.That(_run.ToResult().Failures).IsEquivalentTo([new InstallFailure("Mod", "broken")]);
        await Assert.That(_items.Reports.Single().Error).IsEqualTo("broken");
        await Assert.That(_log.Collector.GetSnapshot().All(record => record.Level == LogLevel.Debug)).IsTrue();
    }

    [Test]
    public async Task AnItemThatCantStart_IsAFailure_LoggedAsAWarning()
    {
        _run.Fail(Item, "It was removed from the Workshop.");

        await Assert.That(_run.ToResult().Failures).IsEquivalentTo([new InstallFailure("Mod", "It was removed from the Workshop.")]);
        await Assert.That(_items.StagesOf(Item.Key)).IsEquivalentTo([ModUpdateItemStage.Failed]);
        await Assert.That(_log.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task ModsCountedAsUpdated_AreUpdatedWithoutATile()
    {
        _run.CountUpdated("ModA, ModB");

        await Assert.That(_run.ToResult().Updated).IsEquivalentTo(["ModA, ModB"]);
        await Assert.That(_items.Reports).IsEmpty();
    }
}