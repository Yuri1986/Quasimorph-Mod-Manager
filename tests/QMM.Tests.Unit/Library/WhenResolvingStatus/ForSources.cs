using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModUpdates.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenResolvingStatus;

public class ForSources
{
    private readonly LibraryFixture _fixture = new();
    private readonly ModUpdateStatusCache _updates = new(new FixedAppDataLocation(Path.GetTempPath()));
    private readonly ModStatusResolver _resolver;

    public ForSources()
    {
        _resolver = new ModStatusResolver(_updates, new ModVersionComparer());
    }

    private static ModStateEntry State(string folder, ModSource source, DateTimeOffset? timeUpdated) =>
        new(folder, folder, "Mod", source, timeUpdated, FakeClock.DefaultStart);

    [Test]
    public async Task ManualAndArchiveMods_AreNotUpdatable()
    {
        var manual = _fixture.Mod("MCM", "Crynano_ModConfigMenu");
        var archive = _fixture.Mod("Zipped", "Zipped", new ArchiveModSource("mod.zip", "ab", FakeClock.DefaultStart));

        await Assert.That(_resolver.Resolve(manual, null)).IsEqualTo(ModStatus.NotUpdatable);
        await Assert.That(_resolver.Resolve(archive, null)).IsEqualTo(ModStatus.NotUpdatable);
    }

    [Test]
    public async Task WorkshopModWithoutRecordedTimeUpdated_HasUnknownBaseline()
    {
        var source = new WorkshopModSource(3348894966);
        var fromFolderName = _fixture.Mod("3348894966 Double Backpack Size", "DoubleBackpackSize", source);
        var noBaseline = _fixture.Mod("3348894966", "DoubleBackpackSize", source, state: State("3348894966", source, null));

        await Assert.That(_resolver.Resolve(fromFolderName, null)).IsEqualTo(ModStatus.UnknownBaseline);
        await Assert.That(_resolver.Resolve(noBaseline, null)).IsEqualTo(ModStatus.UnknownBaseline);
    }

    [Test]
    public async Task WorkshopModWithBaselineAndGitHubMod_AreUpToDate()
    {
        var workshop = new WorkshopModSource(3348894966);
        var tracked = _fixture.Mod(
            "3348894966",
            "DoubleBackpackSize",
            workshop,
            state: State("3348894966", workshop, FakeClock.DefaultStart));
        var gitHub = _fixture.Mod(
            "Tweaks",
            "Tweaks",
            new GitHubModSource("owner", "repo", "*.zip", "v1", FakeClock.DefaultStart, false));

        await Assert.That(_resolver.Resolve(tracked, null)).IsEqualTo(ModStatus.UpToDate);
        await Assert.That(_resolver.Resolve(gitHub, null)).IsEqualTo(ModStatus.UpToDate);
    }

    [Test]
    public async Task ModInTheDisabledList_IsDisabled_WhateverItsSource()
    {
        var mod = _fixture.Mod("3348894966", "DoubleBackpackSize", new WorkshopModSource(3348894966));
        var loadOrder = new ModLoadOrder(["DoubleBackpackSize"], ["DoubleBackpackSize"]);

        await Assert.That(_resolver.Resolve(mod, loadOrder)).IsEqualTo(ModStatus.Disabled);
    }

    [Test]
    public async Task DisabledListComparesNamesCaseSensitively()
    {
        var mod = _fixture.Mod("ShowHunger", "ShowHunger");

        await Assert.That(_resolver.Resolve(mod, new ModLoadOrder([], ["showhunger"]))).IsEqualTo(ModStatus.NotUpdatable);
    }
}