using NSubstitute;

using QMM.Core.SelfUpdate.Models;
using QMM.Core.Settings.Models;
using QMM.Core.Shell.Exceptions;

namespace QMM.Tests.Unit.SelfUpdate.WhenUpdatingQmm;

public class ForManualCopies : NotifyOnlyTestBase
{
    private static readonly SelfUpdateOffer Offer = new(
        "0.1.0",
        "0.1.1",
        "Fixes.",
        new Uri("https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases/tag/v0.1.1"),
        UpdatesInPlace: false);

    [Test]
    public async Task UpdateNow_OpensTheReleasePage_AndNothingElse()
    {
        // Spec acceptance test 19, plain archive: nothing is replaced in place.
        var outcome = await Service.UpdateAsync(Offer, QmmUpdateChannel.Stable, progress: null);

        await Assert.That(outcome).IsEqualTo(SelfUpdateOutcome.ReleasePageOpened);
        await Assert.That(Shell.Opened).IsEquivalentTo(["https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases/tag/v0.1.1"]);
        await Releases.DidNotReceiveWithAnyArgs().GetReleaseAsync(default!, default!, default, default, default);
    }

    [Test]
    public async Task ABrowserFailure_IsThrownForTheDialog()
    {
        Shell.Failure = new ShellLaunchException("No browser.");

        await Assert.That(() => Service.UpdateAsync(Offer, QmmUpdateChannel.Stable, progress: null))
            .Throws<ShellLaunchException>();
    }
}