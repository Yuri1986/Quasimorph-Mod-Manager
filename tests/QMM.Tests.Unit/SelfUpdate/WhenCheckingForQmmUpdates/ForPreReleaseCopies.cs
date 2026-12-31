using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.SelfUpdate.WhenCheckingForQmmUpdates;

public class ForPreReleaseCopies : NotifyOnlyTestBase
{
    [Test]
    [Arguments("0.1.0-rc.1")]
    [Arguments("0.1.0-dev.3")]
    public async Task TheStableChannel_IsUsedAsItIs_AndOffersTheStableRelease(string running)
    {
        // The channel's fallbacks (maintainer, 2026-12-09) replace the old widening to the running copy's own kind.
        Listed(Release("v0.2.0-rc.1"), Release("v0.2.0-dev.5"), Release("v0.1.0"));

        var result = await CreateService(running).CheckAsync(QmmUpdateChannel.Stable);

        await Assert.That(result.Offer).IsNotNull();
        await Assert.That(result.Offer!.CurrentVersion).IsEqualTo(running);
        await Assert.That(result.Offer.NewVersion).IsEqualTo("0.1.0");
    }
}