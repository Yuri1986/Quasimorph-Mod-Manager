using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Unit.Queue;

namespace QMM.Tests.Unit.ModUpdates.WhenUpdatingMods;

public class ForWorkshopMods : QueueRunnerTestBase
{
    private const ulong Id = 3348894966;
    private const string Folder = "3348894966 Double Backpack Size";
    private static readonly DateTimeOffset OldBaseline = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly IGitHubReleaseInstaller _gitHub = Substitute.For<IGitHubReleaseInstaller>();
    private readonly ModUpdater _updater;

    public ForWorkshopMods()
    {
        _updater = new ModUpdater(
            Api,
            new WorkshopItemsInstaller(
                SteamCmd,
                new WorkshopModSourceFactory(FileSystem, new FolderNameSanitizer(), Pipeline.Settings),
                Pipeline.Installer,
                NullLogger<WorkshopItemsInstaller>.Instance),
            _gitHub,
            NullLogger<ModUpdater>.Instance);
    }

    // Installs the item through the queue, then ages its baseline as acceptance test 7 does by hand.
    private async Task<InstalledMod> InstallWithOldBaselineAsync()
    {
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize");
        Queue.With(Entry(Id));
        _ = await Runner.RunAsync();
        var state = (await Pipeline.StateStore.LoadAsync())[Folder];
        var aged = state with { TimeUpdated = OldBaseline };
        await Pipeline.StateStore.SetAsync(aged);
        return _fixture.Mod(Folder, "DoubleBackpackSize", aged.Source, state: aged);
    }

    [Test]
    public async Task AcceptanceTestSeven_UpdateReinstallsTheMod_AndAConfigFileSurvives()
    {
        var mod = await InstallWithOldBaselineAsync();
        FileSystem.File.WriteAllText(ModFile(Folder, "config.txt"), "mine");
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize", new Dictionary<string, string> { ["new.dll"] = "v2" });

        var result = await _updater.UpdateAsync([mod]);

        await Assert.That(result.Updated).IsEquivalentTo(["Double Backpack Size"]);
        await Assert.That(result.Failures).IsEmpty();
        await Assert.That(FileSystem.File.ReadAllText(ModFile(Folder, "config.txt"))).IsEqualTo("mine");
        await Assert.That(FileSystem.File.Exists(ModFile(Folder, "new.dll"))).IsTrue();
        var state = (await Pipeline.StateStore.LoadAsync())[Folder];
        await Assert.That(state.TimeUpdated).IsEqualTo(Updated);
    }

    [Test]
    public async Task AcceptanceTestSeventeen_SyncGivesAnUnknownBaselineOne_InItsOwnFolder()
    {
        // Installed by hand with a Workshop-ID folder name: no state, so the baseline is unknown.
        Pipeline.InstallManually(Folder, "DoubleBackpackSize");
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize");
        var mod = _fixture.Mod(Folder, "DoubleBackpackSize", new WorkshopModSource(Id));

        var result = await _updater.UpdateAsync([mod]);

        await Assert.That(result.Updated.Count).IsEqualTo(1);
        var state = (await Pipeline.StateStore.LoadAsync())[Folder];
        await Assert.That(state.TimeUpdated).IsEqualTo(Updated);
        await Assert.That(FileSystem.Directory.GetDirectories(Pipeline.ModsFolder).Length).IsEqualTo(1);
    }

    [Test]
    public async Task WhenSteamsDetailsFail_NothingIsReinstalled_SoNoBaselineIsLost()
    {
        var mod = await InstallWithOldBaselineAsync();
        SteamCmd.ClearReceivedCalls();
        ApiError = new WorkshopApiError(WorkshopApiErrorKind.Network, "Couldn't reach Steam: offline");

        var result = await _updater.UpdateAsync([mod]);

        await Assert.That(result.Updated).IsEmpty();
        await Assert.That(result.Failures.Single().Error).Contains("Couldn't reach Steam: offline");
        await SteamCmd.DidNotReceive().DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>());
        await Assert.That((await Pipeline.StateStore.LoadAsync())[Folder].TimeUpdated).IsEqualTo(OldBaseline);
    }

    [Test]
    public async Task AnItemRemovedFromTheWorkshop_Fails_AndKeepsItsFolder()
    {
        var mod = _fixture.Mod("1000009 Gone", "Gone", new WorkshopModSource(1000009));

        var result = await _updater.UpdateAsync([mod]);

        await Assert.That(result.Failures.Single().Error).IsEqualTo(ModUpdater.RemovedReason);
        await SteamCmd.DidNotReceive().DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ManualAndArchiveMods_AreSkipped()
    {
        var result = await _updater.UpdateAsync([_fixture.Mod("MCM", "Crynano_ModConfigMenu")]);

        await Assert.That(result.Updated).IsEmpty();
        await Assert.That(result.Failures).IsEmpty();
        await Api.DidNotReceive().GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>());
    }
}