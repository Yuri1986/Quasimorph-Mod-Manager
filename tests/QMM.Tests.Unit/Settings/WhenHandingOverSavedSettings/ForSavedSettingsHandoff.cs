using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenHandingOverSavedSettings;

public class ForSavedSettingsHandoff
{
    private readonly SavedSettingsHandoff _handoff = new();

    [Test]
    public async Task NothingOffered_TakesNothing()
    {
        await Assert.That(_handoff.Take()).IsNull();
    }

    [Test]
    public async Task AnOffer_IsTakenOnce()
    {
        var saved = new SettingsFile { LogRetentionDays = 30 };

        _handoff.Offer(saved);

        await Assert.That(_handoff.Take()).IsSameReferenceAs(saved);
        await Assert.That(_handoff.Take()).IsNull();
    }

    [Test]
    public async Task AWithdrawnOffer_IsNotTaken()
    {
        _handoff.Offer(new SettingsFile());

        _handoff.Withdraw();

        await Assert.That(_handoff.Take()).IsNull();
    }

    [Test]
    public async Task ALaterOffer_ReplacesAnEarlierOne()
    {
        var later = new SettingsFile { LogRetentionDays = 2 };
        _handoff.Offer(new SettingsFile { LogRetentionDays = 1 });

        _handoff.Offer(later);

        await Assert.That(_handoff.Take()).IsSameReferenceAs(later);
    }
}