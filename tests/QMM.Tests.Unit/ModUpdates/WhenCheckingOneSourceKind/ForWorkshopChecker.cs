using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenCheckingOneSourceKind;

public class ForWorkshopChecker
{
    private static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly IWorkshopApiClient _api = Substitute.For<IWorkshopApiClient>();
    private readonly WorkshopUpdateChecker _checker;
    private readonly ModUpdateCheckState _state = new(StringComparer.Ordinal);

    public ForWorkshopChecker()
    {
        _checker = new WorkshopUpdateChecker(_api, new WorkshopAddresses(), NullLogger<WorkshopUpdateChecker>.Instance);
        _api.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>()).Returns(call =>
            new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(
                [.. call.Arg<IEnumerable<ulong>>().Select(id => new WorkshopItemLookup(
                    id,
                    WorkshopItemStatus.Ok,
                    new WorkshopItemDetails(id, $"Item {id}", Baseline.AddDays(1))))]));
    }

    private InstalledMod Workshop(ulong id, bool pinned = false)
    {
        var folder = $"{id} Mod";
        var source = new WorkshopModSource(id, pinned);
        return _fixture.Mod(folder, $"Mod{id}", source, state: new ModStateEntry(folder, "", $"Mod{id}", source, Baseline, FakeClock.DefaultStart));
    }

    [Test]
    public async Task OnlyWorkshopMods_AreAskedFor_PinnedOnesToo_InOneCall()
    {
        var gitHub = _fixture.Mod("Tweaks", "Tweaks", new GitHubModSource("owner", "repo", "*.zip", "v1", Baseline, false));
        var manual = _fixture.Mod("MCM", "MCM");

        await _checker.CheckAsync([Workshop(1), gitHub, Workshop(2, pinned: true), manual], _state, CancellationToken.None);

        await _api.Received(1).GetDetailsAsync(Arg.Is<IEnumerable<ulong>>(ids => ids.SequenceEqual(new ulong[] { 1, 2 })), Arg.Any<CancellationToken>());
        var result = _state.ToResult([]);
        await Assert.That(result.Checked).IsEquivalentTo(["1 Mod", "2 Mod"]);
        await Assert.That(result.Versions["1 Mod"].UpdatedAt).IsEqualTo(Baseline.AddDays(1));
        await Assert.That(_state.TitleOf("2 Mod")).IsEqualTo("Item 2");
    }

    [Test]
    public async Task WithoutWorkshopMods_SteamIsNotAsked()
    {
        await _checker.CheckAsync([_fixture.Mod("MCM", "MCM")], _state, CancellationToken.None);

        await _api.DidNotReceiveWithAnyArgs().GetDetailsAsync(default!, default);
        await Assert.That(_state.ToResult([]).Checked).IsEmpty();
    }
}