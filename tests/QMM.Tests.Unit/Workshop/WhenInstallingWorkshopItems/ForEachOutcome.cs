using NSubstitute;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Exceptions;
using QMM.Core.Installation.Models;

namespace QMM.Tests.Unit.Workshop.WhenInstallingWorkshopItems;

/// <summary>
/// The downloaded copy of an item stays only when the item was installed (the installer then owns it); a failed or
/// cancelled install deletes it.
/// </summary>
public class ForEachOutcome : WorkshopItemsInstallerTestBase
{
    [Test]
    public async Task AnInstalledItem_KeepsItsCopy()
    {
        Installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>())
            .Returns(Result(ModInstallStatus.Installed));

        await InstallAllAsync(Request(1));

        await Sources[1].DidNotReceive().CleanUpAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AnInstallThatTheUserCancelled_DeletesTheCopy()
    {
        Installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>())
            .Returns(Result(ModInstallStatus.Cancelled));

        await InstallAllAsync(Request(1));

        await Sources[1].Received(1).CleanUpAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AFailedInstall_DeletesTheCopy_AndTheNextItemStillInstalls()
    {
        Installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>())
            .Returns(
                _ => Task.FromException<ModInstallResult>(new ModInstallException("No room.")),
                _ => Task.FromResult(Result(ModInstallStatus.Installed)));

        await InstallAllAsync(Request(1), Request(2));

        await Sources[1].Received(1).CleanUpAsync(Arg.Any<CancellationToken>());
        await Sources[2].DidNotReceive().CleanUpAsync(Arg.Any<CancellationToken>());
    }

    private static ModInstallResult Result(ModInstallStatus status) =>
        new(status, "1 Mod", "Mod", TargetFolderReason.New, [], [], true, [], []);
}