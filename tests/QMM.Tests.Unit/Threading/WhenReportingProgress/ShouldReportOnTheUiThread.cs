using NSubstitute;

using QMM.App.Threading.Abstractions;
using QMM.App.Threading.Services;

namespace QMM.Tests.Unit.Threading.WhenReportingProgress;

public class ShouldReportOnTheUiThread
{
    [Test]
    public async Task TheValue_IsShownOnlyWhenTheDispatcherRunsThePostedWork()
    {
        var dispatcher = Substitute.For<IUiDispatcher>();
        Action? posted = null;
        dispatcher.When(d => d.Post(Arg.Any<Action>())).Do(call => posted = call.Arg<Action>());
        var shown = new List<int>();
        var progress = new DispatchedProgress<int>(dispatcher, shown.Add);

        progress.Report(42);
        await Assert.That(shown).IsEmpty();

        posted!();
        await Assert.That(shown).IsEquivalentTo([42]);
    }
}