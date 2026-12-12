using NSubstitute;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.SteamCmd.Exceptions;
using QMM.Core.SteamCmd.Models;

namespace QMM.Tests.Unit.Workshop.WhenInstallingWorkshopItems;

public class ForCancellation : WorkshopItemsInstallerTestBase
{
    [Test]
    public async Task ACancelledInstall_DeletesTheCopiesOfTheCurrentAndEveryLaterItem()
    {
        Installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>())
            .Returns<Task<ModInstallResult>>(_ => throw new OperationCanceledException());

        await Assert.That(() => InstallAllAsync(Request(1), Request(2), Request(3))).Throws<OperationCanceledException>();
        await Assert.That(Sources.Keys).IsEquivalentTo([1UL, 2UL, 3UL]);
        foreach (var source in Sources.Values)
        {
            await source.Received(1).CleanUpAsync(Arg.Any<CancellationToken>());
        }
    }

    [Test]
    public async Task ACancelledDownload_DeletesTheCopiesOfTheItemsAlreadyDownloaded()
    {
        // CS-A2: SteamCMD downloaded item 1 in an earlier run before the cancel; nothing was installed yet.
        SteamCmd.DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns<Task<SteamCmdDownloadResult>>(_ => throw new SteamCmdDownloadCancelledException(
                [new SteamCmdItemResult(1, "content-1", null)],
                new OperationCanceledException()));

        await Assert.That(() => InstallAllAsync(Request(1), Request(2))).Throws<OperationCanceledException>();
        await Assert.That(Sources.Keys).IsEquivalentTo([1UL]);
        await Sources[1].Received(1).CleanUpAsync(Arg.Any<CancellationToken>());
        await Installer.DidNotReceive().InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ACallerThatStopsEarly_LeavesNoCopiesOfTheItemsItNeverReached()
    {
        Installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>())
            .Returns(new ModInstallResult(ModInstallStatus.Installed, "1 Mod", "Mod", TargetFolderReason.New, [], [], true, [], []));

        await foreach (var _ in Items.InstallAsync([Request(1), Request(2), Request(3)]))
        {
            break;
        }

        await Sources[1].DidNotReceive().CleanUpAsync(Arg.Any<CancellationToken>());
        await Sources[2].Received(1).CleanUpAsync(Arg.Any<CancellationToken>());
        await Sources[3].Received(1).CleanUpAsync(Arg.Any<CancellationToken>());
    }
}