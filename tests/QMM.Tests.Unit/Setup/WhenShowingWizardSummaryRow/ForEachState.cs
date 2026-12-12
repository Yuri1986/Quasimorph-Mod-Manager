using QMM.App.Setup.Models;
using QMM.App.Setup.ViewModels;

namespace QMM.Tests.Unit.Setup.WhenShowingWizardSummaryRow;

public class ForEachState
{
    [Test]
    [Arguments(WizardSummaryState.Ok, true, false, false, "✓")]
    [Arguments(WizardSummaryState.Warning, false, true, false, "⚠")]
    [Arguments(WizardSummaryState.Invalid, false, false, true, "✗")]
    public async Task ShowsOneStateAndOffersFixUnlessOk(
        WizardSummaryState state,
        bool isOk,
        bool isWarning,
        bool isInvalid,
        string symbol)
    {
        var row = new WizardSummaryRowViewModel("Id", "Label", "Value", state, () => { });

        await Assert.That(row.IsOk).IsEqualTo(isOk);
        await Assert.That(row.IsWarning).IsEqualTo(isWarning);
        await Assert.That(row.IsInvalid).IsEqualTo(isInvalid);
        await Assert.That(row.Symbol).IsEqualTo(symbol);
        await Assert.That(row.CanFix).IsEqualTo(!isOk);
    }
}