using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.Operations.Models;
using QMM.App.WorkshopBrowser.ViewModels;
using QMM.Tests.Common.WorkshopBrowser.Services;

using TUnit.Assertions.Enums;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenUsingPageBadges;

/// <summary>
/// The page's messages start their work without awaiting it: a failure is logged where it happens, and the next Add
/// still runs.
/// </summary>
public class ForFailures
{
    private readonly WorkshopBrowserViewModelBuilder _builder = new();
    private readonly FakeLogger<WorkshopBrowserViewModel> _logger = new();

    public ForFailures()
    {
        _builder.Logger = _logger;
    }

    private FakeWorkshopWebView WebView => _builder.WebViews.Last;

    [Test]
    public async Task AFailedAdd_IsLoggedAsAnError_AndTheNextAddStillRuns()
    {
        var answer = new TaskCompletionSource<GuardDecision>();
        _builder.Guard.PendingAnswer = answer;
        var browser = _builder.Build();
        browser.Open();
        WebView.Post("""{"type":"add","id":"3842888790"}""");
        WebView.Post("""{"type":"add","id":"3732022272"}""");

        _builder.Guard.PendingAnswer = null;
        var failure = new InvalidOperationException("guard broke");
        answer.SetException(failure);
        await WaitUntilIdle(browser);

        var error = _logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Error);
        await Assert.That(error.Exception).IsSameReferenceAs(failure);
        await Assert.That(error.Message).IsEqualTo("The Workshop browser couldn't add a Workshop item to the queue");
        await Assert.That(_builder.AddToQueue.Inputs.Select(inputs => inputs.Single().WorkshopId))
            .IsEquivalentTo([(ulong?)3732022272], CollectionOrdering.Matching);
        await Assert.That(browser.IsBusy).IsFalse();
    }

    private static async Task WaitUntilIdle(WorkshopBrowserViewModel browser)
    {
        for (var i = 0; i < 100 && browser.IsBusy; i++)
        {
            await Task.Delay(10);
        }
    }
}