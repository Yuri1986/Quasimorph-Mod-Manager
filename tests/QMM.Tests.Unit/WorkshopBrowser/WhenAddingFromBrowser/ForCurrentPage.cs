using QMM.App.Operations.Models;
using QMM.Core.Operations.Models;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenAddingFromBrowser;

/// <summary>
/// Spec "Toolbar Add to queue": enabled whenever the current URL has an ID; the queue's add workflow does the details
/// call and the app check.
/// </summary>
public class ForCurrentPage
{
    private const string Item = "https://steamcommunity.com/sharedfiles/filedetails/?id=3348894966";

    private readonly WorkshopBrowserViewModelBuilder _builder = new();

    [Test]
    public async Task APageWithoutAnId_CantBeAdded()
    {
        var browser = _builder.Build();
        browser.Open();

        await Assert.That(browser.AddToQueueCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task AnItemPage_IsQueuedByItsId_AfterTheGuard()
    {
        _builder.AddToQueue.Notice = "Added 1 to the queue: Double Backpack Size.";
        var browser = _builder.Build();
        browser.Open();
        _builder.WebViews.Last.Follow(new Uri(Item));

        await Assert.That(browser.AddToQueueCommand.CanExecute(null)).IsTrue();
        await browser.AddToQueueCommand.ExecuteAsync(null);

        await Assert.That(_builder.Guard.Requests).IsEquivalentTo([Operation.AddFromWorkshop]);
        await Assert.That(_builder.AddToQueue.Inputs.Single().Single())
            .IsEqualTo(new ClassifiedInput(Item, ModInputKind.Workshop, WorkshopId: 3348894966));
        await Assert.That(browser.Notice).IsEqualTo("Added 1 to the queue: Double Backpack Size.");
        await Assert.That(browser.IsBusy).IsFalse();
    }

    [Test]
    public async Task ARefusedGuard_QueuesNothing()
    {
        _builder.Guard.Decision = GuardDecision.Refused;
        var browser = _builder.Build();
        browser.Open();
        _builder.WebViews.Last.Follow(new Uri(Item));

        await browser.AddToQueueCommand.ExecuteAsync(null);

        await Assert.That(_builder.AddToQueue.Inputs).IsEmpty();
        await Assert.That(browser.Notice).IsNull();
    }
}