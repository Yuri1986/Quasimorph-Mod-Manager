using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenResolvingStatus;

public class ForUpdateChecks
{
    private static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly ModUpdateStatusCache _updates = new();
    private readonly ModStatusResolver _resolver;

    public ForUpdateChecks()
    {
        _resolver = new ModStatusResolver(_updates, new ModVersionComparer());
    }

    private InstalledMod WorkshopMod(DateTimeOffset? baseline, bool pinned = false)
    {
        var source = new WorkshopModSource(1000001, pinned);
        return _fixture.Mod("1000001 Mod", "Mod", source, state: new ModStateEntry("1000001 Mod", "Mod", "Mod", source, baseline, FakeClock.DefaultStart));
    }

    private InstalledMod GitHubMod(bool pinned = false) =>
        _fixture.Mod("Repo", "Repo", new GitHubModSource("owner", "Repo", "*.zip", "v1", Baseline, false, pinned));

    private void Found(string folder, RemoteModVersion version) =>
        _updates.Apply(new ModUpdateCheckResult([], new Dictionary<string, RemoteModVersion> { [folder] = version }, [], new HashSet<string>()));

    [Test]
    public async Task BeforeAnyCheck_AWorkshopModWithABaseline_IsUpToDate()
    {
        await Assert.That(_resolver.Resolve(WorkshopMod(Baseline), null)).IsEqualTo(ModStatus.UpToDate);
    }

    [Test]
    public async Task ANewerVersionFound_IsUpdateAvailable_UntilTheBaselineCatchesUp()
    {
        Found("1000001 Mod", new RemoteModVersion(RemoteModVersionKind.Available, Baseline.AddDays(1)));

        await Assert.That(_resolver.Resolve(WorkshopMod(Baseline), null)).IsEqualTo(ModStatus.UpdateAvailable);
        await Assert.That(_resolver.Resolve(WorkshopMod(Baseline.AddDays(1)), null)).IsEqualTo(ModStatus.UpToDate);
    }

    [Test]
    public async Task ARemovedItem_IsRemovedFromWorkshop()
    {
        Found("1000001 Mod", RemoteModVersion.RemovedFromWorkshop);

        await Assert.That(_resolver.Resolve(WorkshopMod(Baseline), null)).IsEqualTo(ModStatus.RemovedFromWorkshop);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ABannedItem_IsBannedOnWorkshop_AlsoWithAnUnknownBaseline(bool knownBaseline)
    {
        Found("1000001 Mod", new RemoteModVersion(RemoteModVersionKind.Banned, Baseline.AddDays(1), BanReason: "Malware"));

        await Assert.That(_resolver.Resolve(WorkshopMod(knownBaseline ? Baseline : null), null))
            .IsEqualTo(ModStatus.BannedOnWorkshop);
    }

    [Test]
    public async Task APinnedWorkshopMod_IsPinned_BeforeAnyCheck_AndWithAnUnknownBaseline()
    {
        await Assert.That(_resolver.Resolve(WorkshopMod(Baseline, pinned: true), null)).IsEqualTo(ModStatus.Pinned);
        await Assert.That(_resolver.Resolve(WorkshopMod(null, pinned: true), null)).IsEqualTo(ModStatus.Pinned);
    }

    [Test]
    public async Task APinnedWorkshopMod_WithANewerVersionFound_IsPinnedUpdateAvailable()
    {
        Found("1000001 Mod", new RemoteModVersion(RemoteModVersionKind.Available, Baseline.AddDays(1)));

        await Assert.That(_resolver.Resolve(WorkshopMod(Baseline, pinned: true), null)).IsEqualTo(ModStatus.PinnedUpdateAvailable);
        await Assert.That(_resolver.Resolve(WorkshopMod(Baseline.AddDays(1), pinned: true), null)).IsEqualTo(ModStatus.Pinned);
    }

    [Test]
    public async Task APinnedWorkshopMod_StaysPinned_WhenItsItemWasRemoved()
    {
        Found("1000001 Mod", RemoteModVersion.RemovedFromWorkshop);

        await Assert.That(_resolver.Resolve(WorkshopMod(Baseline, pinned: true), null)).IsEqualTo(ModStatus.Pinned);
    }

    [Test]
    public async Task ABan_WinsOverAPin()
    {
        Found("1000001 Mod", new RemoteModVersion(RemoteModVersionKind.Banned, Baseline.AddDays(1), BanReason: "Malware"));

        await Assert.That(_resolver.Resolve(WorkshopMod(Baseline, pinned: true), null)).IsEqualTo(ModStatus.BannedOnWorkshop);
    }

    [Test]
    public async Task AMissingRelease_IsReleaseMissing()
    {
        Found("Repo", RemoteModVersion.ReleaseMissing);

        await Assert.That(_resolver.Resolve(GitHubMod(), null)).IsEqualTo(ModStatus.ReleaseMissing);
    }

    [Test]
    public async Task ANewerRelease_IsUpdateAvailable()
    {
        Found("Repo", new RemoteModVersion(RemoteModVersionKind.Available, Baseline.AddDays(1), "v2"));

        await Assert.That(_resolver.Resolve(GitHubMod(), null)).IsEqualTo(ModStatus.UpdateAvailable);
    }

    [Test]
    public async Task APinnedGitHubMod_IsPinned()
    {
        await Assert.That(_resolver.Resolve(GitHubMod(pinned: true), null)).IsEqualTo(ModStatus.Pinned);
    }

    [Test]
    public async Task AnUnknownBaseline_StaysUnknown_WhateverACheckFound()
    {
        Found("1000001 Mod", new RemoteModVersion(RemoteModVersionKind.Available, Baseline.AddDays(1)));

        await Assert.That(_resolver.Resolve(WorkshopMod(null), null)).IsEqualTo(ModStatus.UnknownBaseline);
    }
}