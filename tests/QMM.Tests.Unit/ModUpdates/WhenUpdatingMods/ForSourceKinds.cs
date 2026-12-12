using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Installation.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenUpdatingMods;

/// <summary>
/// The updater over scripted per-kind updaters.
/// </summary>
public class ForSourceKinds
{
    private readonly LibraryFixture _fixture = new();
    private readonly IModSourceUpdater _first = Substitute.For<IModSourceUpdater>();
    private readonly IModSourceUpdater _second = Substitute.For<IModSourceUpdater>();
    private readonly ModUpdater _updater;

    public ForSourceKinds()
    {
        _updater = new ModUpdater([_first, _second], NullLogger<ModUpdater>.Instance);
    }

    [Test]
    public async Task EveryKindReportsItsTilesWaiting_BeforeAnyKindUpdates()
    {
        IReadOnlyList<InstalledMod> mods = [_fixture.Mod("A", "A")];

        await _updater.UpdateAsync(mods);

        Received.InOrder(() =>
        {
            _first.ReportWaiting(mods, Arg.Any<ModUpdateRunState>());
            _second.ReportWaiting(mods, Arg.Any<ModUpdateRunState>());
            _first.UpdateAsync(mods, Arg.Any<ModUpdateRunState>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
            _second.UpdateAsync(mods, Arg.Any<ModUpdateRunState>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>());
        });
        var runs = _first.ReceivedCalls().Concat(_second.ReceivedCalls()).Select(call => call.GetArguments()[1]).Distinct().ToList();
        await Assert.That(runs.Count).IsEqualTo(1);
    }

    [Test]
    public async Task TheResult_HoldsWhatEveryKindRecorded()
    {
        _first.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Do<ModUpdateRunState>(run =>
                run.Record(new ModUpdateItem("a", "A", ModUpdateItemKind.Workshop), InstallOutcomeStatus.Installed, null, ["warning"])),
            Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        _second.UpdateAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Do<ModUpdateRunState>(run =>
                run.Record(new ModUpdateItem("b", "B", ModUpdateItemKind.GitHub), InstallOutcomeStatus.Failed, "broken", [])),
            Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        var result = await _updater.UpdateAsync([]);

        await Assert.That(result.Updated).IsEquivalentTo(["A"]);
        await Assert.That(result.Failures).IsEquivalentTo([new InstallFailure("B", "broken")]);
        await Assert.That(result.Warnings).IsEquivalentTo(["warning"]);
    }
}