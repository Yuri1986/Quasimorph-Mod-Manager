using QMM.App.Library.Services;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.Library.WhenFormattingModText;

/// <summary>
/// Issue #131: the details panel's Version shows a GitHub mod's installed release, not only its status.
/// </summary>
public class ForVersions
{
    private static readonly GitHubModSource GitHub = new("NBKRedSpy", "QM_CapAttack", "*.zip", "v1.5.5", null, false);

    private readonly ModStateFormatter _states = new(new LocalTimeFormatter(TimeProvider.System));
    private readonly LibraryFixture _fixture = new();

    [Test]
    public async Task APinnedGitHubMod_ShowsItsTag()
    {
        var mod = _fixture.Mod("QM_CapAttack", "QM_CapAttack", GitHub with { Pinned = true });

        await Assert.That(_states.FormatDetailsStatus(mod, ModStatus.Pinned, null)).IsEqualTo("v1.5.5 · Pinned");
    }

    [Test]
    public async Task AnOutdatedGitHubMod_ShowsBothTags()
    {
        var mod = _fixture.Mod("QM_CapAttack", "QM_CapAttack", GitHub);
        var remote = new RemoteModVersion(RemoteModVersionKind.Available, DateTimeOffset.UnixEpoch, "v1.6.0");

        await Assert.That(_states.FormatDetailsStatus(mod, ModStatus.UpdateAvailable, remote)).IsEqualTo("v1.5.5 · Update available: v1.6.0");
        await Assert.That(_states.FormatDetailsStatus(mod, ModStatus.UpToDate, remote)).IsEqualTo("v1.5.5 · Up to date");
    }

    [Test]
    public async Task APinnedWorkshopMod_SaysSo_AndNamesANewerVersion()
    {
        var mod = _fixture.Mod("1 Mod", "Mod", new WorkshopModSource(1, Pinned: true));

        await Assert.That(_states.FormatDetailsStatus(mod, ModStatus.Pinned, null)).IsEqualTo("Pinned");
        await Assert.That(_states.FormatDetailsStatus(mod, ModStatus.PinnedUpdateAvailable, null))
            .IsEqualTo("Pinned · newer version on the Workshop");
    }

    [Test]
    public async Task OtherSources_ShowTheStatusOnly()
    {
        var workshop = _fixture.Mod("1 Mod", "Mod", new WorkshopModSource(1));
        var manual = _fixture.Mod("Manual", "Manual");

        await Assert.That(_states.FormatDetailsStatus(workshop, ModStatus.UpdateAvailable, new RemoteModVersion(RemoteModVersionKind.Available, DateTimeOffset.UnixEpoch)))
            .IsEqualTo("Update available");
        await Assert.That(_states.FormatDetailsStatus(manual, ModStatus.NotUpdatable, null)).IsEqualTo("Not updatable");
    }
}