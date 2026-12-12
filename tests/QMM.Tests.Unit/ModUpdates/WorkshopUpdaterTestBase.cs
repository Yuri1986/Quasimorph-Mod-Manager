using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Storage.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Unit.Queue;

namespace QMM.Tests.Unit.ModUpdates;

/// <summary>
/// The real <see cref="ModUpdater" />, <see cref="WorkshopModUpdater" /> and <see cref="WorkshopItemsInstaller" /> over the queue runner's pipeline, with
/// one Workshop item that a test installs through the download queue first.
/// </summary>
public abstract class WorkshopUpdaterTestBase : QueueRunnerTestBase
{
    protected const ulong Id = 3348894966;
    protected const string Folder = "3348894966 Double Backpack Size";
    protected static readonly DateTimeOffset OldBaseline = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    protected WorkshopUpdaterTestBase()
    {
        Updater = new ModUpdater(
            [
                new WorkshopModUpdater(
                    Api,
                    new WorkshopInstallPlanner(),
                    new WorkshopItemsInstaller(
                        SteamCmd,
                        new WorkshopModSourceFactory(FileSystem, new PathContainment(FileSystem, Pipeline.Location), new FolderNameSanitizer(), Pipeline.Settings),
                        Pipeline.Installer,
                        NullLogger<WorkshopItemsInstaller>.Instance),
                    NullLogger<WorkshopModUpdater>.Instance),
                new GitHubModUpdater(GitHubInstaller),
            ],
            NullLogger<ModUpdater>.Instance);
    }

    protected LibraryFixture Fixture { get; } = new();

    protected IGitHubReleaseInstaller GitHubInstaller { get; } = Substitute.For<IGitHubReleaseInstaller>();

    protected ModUpdater Updater { get; }

    /// <summary>
    /// Installs the item through the queue, then stores its state as <paramref name="change" /> makes it (acceptance
    /// test 7 ages the baseline by hand) and returns the installed mod with that state.
    /// </summary>
    protected async Task<InstalledMod> InstallThroughTheQueueAsync(Func<ModStateEntry, ModStateEntry> change)
    {
        Publish(Id, "Double Backpack Size", "DoubleBackpackSize");
        Queue.With(Entry(Id));
        _ = await Runner.RunAsync();
        var state = change((await Pipeline.StateStore.LoadAsync())[Folder]);
        await Pipeline.StateStore.SetAsync(state);
        return Fixture.Mod(Folder, "DoubleBackpackSize", state.Source, state: state);
    }
}