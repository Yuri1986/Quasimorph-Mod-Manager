using NSubstitute;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;

namespace QMM.Tests.Unit.Workshop.WhenInstallingWorkshopItems;

/// <summary>
/// An error the installer doesn't turn into a failed item still deletes SteamCMD's copy of every item not installed,
/// the current one included, and reaches the caller.
/// </summary>
public class ForAnUnexpectedError : WorkshopItemsInstallerTestBase
{
    [Test]
    public async Task TheCopiesOfTheCurrentAndEveryLaterItemAreDeleted_AndTheErrorIsRethrown()
    {
        Installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>())
            .Returns<Task<ModInstallResult>>(_ => throw new InvalidOperationException("unexpected"));

        await Assert.That(() => InstallAllAsync(Request(1), Request(2))).ThrowsExactly<InvalidOperationException>();
        await Assert.That(Sources.Keys).IsEquivalentTo([1UL, 2UL]);
        foreach (var source in Sources.Values)
        {
            await source.Received(1).CleanUpAsync(Arg.Any<CancellationToken>());
        }
    }
}