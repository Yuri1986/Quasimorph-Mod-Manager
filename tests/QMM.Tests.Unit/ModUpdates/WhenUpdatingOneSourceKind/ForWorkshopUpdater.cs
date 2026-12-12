using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.ModUpdates.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenUpdatingOneSourceKind;

public class ForWorkshopUpdater
{
    private readonly LibraryFixture _fixture = new();
    private readonly IWorkshopApiClient _api = Substitute.For<IWorkshopApiClient>();
    private readonly WorkshopModUpdater _updater;
    private readonly RecordingItemProgress _items = new();
    private readonly ModUpdateRunState _run;

    public ForWorkshopUpdater()
    {
        _updater = new WorkshopModUpdater(_api, new WorkshopInstallPlanner(), Substitute.For<IWorkshopItemsInstaller>(), NullLogger<WorkshopModUpdater>.Instance);
        _run = new ModUpdateRunState(_items, NullLogger.Instance);
    }

    [Test]
    public async Task OnlyUnpinnedWorkshopItems_GetATile_OneAnItem()
    {
        InstalledMod[] mods =
        [
            _fixture.Mod("1 Mod", "Mod1", new WorkshopModSource(1)),
            _fixture.Mod("1 Copy", "Mod1", new WorkshopModSource(1)),
            _fixture.Mod("2 Mod", "Mod2", new WorkshopModSource(2, Pinned: true)),
            _fixture.Mod("Tweaks", "Tweaks", new GitHubModSource("owner", "repo", "*.zip", "v1", null, false)),
        ];

        _updater.ReportWaiting(mods, _run);

        await Assert.That(_items.Reports.Select(report => report.Key)).IsEquivalentTo(["workshop:1"]);
        await Assert.That(_items.Reports.Single().Stage).IsEqualTo(ModUpdateItemStage.Waiting);
    }

    [Test]
    public async Task WithoutUnpinnedWorkshopItems_SteamIsNotAsked()
    {
        await _updater.UpdateAsync([_fixture.Mod("2 Mod", "Mod2", new WorkshopModSource(2, Pinned: true))], _run, null, CancellationToken.None);

        await _api.DidNotReceiveWithAnyArgs().GetDetailsAsync(default!, default);
        await Assert.That(_items.Reports).IsEmpty();
    }
}