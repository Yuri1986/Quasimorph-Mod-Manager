using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.App.Library.Services;
using QMM.App.ModUpdates.Services;
using QMM.App.Shell.Services;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Operations.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenPinningGitHubMod;

/// <summary>
/// Issue #131: a GitHub mod added from a release link is pinned, and Unpin lets it follow new releases again.
/// </summary>
public class ForPinWorkflow
{
    private const string Folder = "NBKRedSpy_QM_ExtraDeployChecks";

    private static readonly DateTimeOffset Published = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly GitHubModSource Pinned = new("NBKRedSpy", "QM_ExtraDeployChecks", "*.zip", "v1.5.5", Published, false, Pinned: true);
    private static readonly RemoteModVersion Newer = new(RemoteModVersionKind.Available, Published.AddDays(7), "v1.6.0");

    private readonly IModPinning _pinning = Substitute.For<IModPinning>();
    private readonly IModUpdateChecker _checker = Substitute.For<IModUpdateChecker>();
    private readonly ModUpdateStatusCache _statuses = new(new FixedAppDataLocation(Path.GetTempPath()));
    private readonly RecordingDialogService _dialogs = new();
    private readonly LibraryRefreshRequests _refresh = new();
    private readonly InstalledMod _mod;
    private readonly ModPinWorkflow _workflow;
    private IReadOnlyList<InstalledMod>? _checked;
    private int _refreshCount;

    public ForPinWorkflow()
    {
        _mod = new LibraryFixture().Mod(
            Folder,
            Folder,
            Pinned,
            state: new ModStateEntry(Folder, "Extra Deploy Checks", Folder, Pinned, null, FakeClock.DefaultStart));
        _refresh.Requested += (_, _) => _refreshCount++;
        _checker.CheckAsync(Arg.Do<IReadOnlyList<InstalledMod>>(mods => _checked = mods), Arg.Any<CancellationToken>())
            .Returns(new ModUpdateCheckResult(
                [],
                new Dictionary<string, RemoteModVersion>(StringComparer.OrdinalIgnoreCase) { [Folder] = Newer },
                [],
                new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Folder }));
        var check = new ModUpdateCheck(
            new OperationTracker(),
            new FakeLibraryLoader(),
            _checker,
            _statuses,
            _dialogs,
            new StatusNotes(new ImmediateUiDispatcher()),
            NullLogger<ModUpdateCheck>.Instance);
        _workflow = new ModPinWorkflow(_pinning, check, _refresh, _dialogs, NullLogger<ModPinWorkflow>.Instance);
    }

    [Test]
    public async Task Unpin_ChecksTheModUnpinned_AndRemembersTheNewerRelease()
    {
        _pinning.UnpinAsync(Folder, Arg.Any<CancellationToken>()).Returns(Pinned with { Pinned = false });

        await _workflow.UnpinAsync(_mod);

        await Assert.That(_checked).IsNotNull();
        await Assert.That(_checked!.Single().Source).IsEqualTo(Pinned with { Pinned = false });
        await Assert.That(_statuses.Get(Folder)).IsEqualTo(Newer);
        await Assert.That(_refreshCount).IsEqualTo(1);
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task UnpinAWorkshopMod_ChecksItsItemUnpinned()
    {
        var pinned = new WorkshopModSource(3348894966, Pinned: true);
        var mod = new LibraryFixture().Mod(
            "3348894966",
            "DoubleBackpackSize",
            pinned,
            state: new ModStateEntry("3348894966", "Double Backpack Size", "DoubleBackpackSize", pinned, Published, FakeClock.DefaultStart));
        _pinning.UnpinAsync("3348894966", Arg.Any<CancellationToken>()).Returns(new WorkshopModSource(3348894966));

        await _workflow.UnpinAsync(mod);

        await Assert.That(_checked!.Single().Source).IsEqualTo(new WorkshopModSource(3348894966));
        await Assert.That(_checked!.Single().State!.Source).IsEqualTo(new WorkshopModSource(3348894966));
        await Assert.That(_refreshCount).IsEqualTo(1);
    }

    [Test]
    public async Task Pin_DoesNotCheck_ButRefreshesTheLibrary()
    {
        _pinning.PinAsync(Folder, Arg.Any<CancellationToken>()).Returns(Pinned);

        await _workflow.PinAsync(_mod with { Source = Pinned with { Pinned = false } });

        await _checker.DidNotReceive().CheckAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<CancellationToken>());
        await Assert.That(_refreshCount).IsEqualTo(1);
    }

    [Test]
    public async Task AModQmmDidNotRecord_ShowsWhy_AndChangesNothing()
    {
        _pinning.UnpinAsync(Folder, Arg.Any<CancellationToken>()).Returns((ModSource?)null);

        await _workflow.UnpinAsync(_mod);

        await Assert.That(_dialogs.Shown.Single().Message).IsEqualTo(ModPinWorkflow.NotTrackedMessage);
        await _checker.DidNotReceive().CheckAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Any<CancellationToken>());
        await Assert.That(_refreshCount).IsEqualTo(0);
    }

    [Test]
    public async Task AStateFileThatCantBeWritten_ShowsTheError()
    {
        _pinning.UnpinAsync(Folder, Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("state.json is locked"));

        await _workflow.UnpinAsync(_mod);

        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo(ModPinWorkflow.PinFailedTitle);
        await Assert.That(_dialogs.Shown.Single().Message).IsEqualTo("state.json is locked");
        await Assert.That(_refreshCount).IsEqualTo(0);
    }
}