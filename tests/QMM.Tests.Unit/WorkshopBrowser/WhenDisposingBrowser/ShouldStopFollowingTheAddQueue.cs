using NSubstitute;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenDisposingBrowser;

/// <summary>
/// The browser follows the Add to queue runs' busy state until it is disposed, and then lets go of the queue's event.
/// </summary>
public class ShouldStopFollowingTheAddQueue
{
    private readonly WorkshopBrowserViewModelBuilder _builder = new();
    private readonly IWorkshopAddQueue _adds = Substitute.For<IWorkshopAddQueue>();

    [Test]
    public async Task BeforeDisposing_ItFollowsTheBusyState()
    {
        _builder.Adds = _adds;
        using var browser = _builder.Build();
        _adds.IsBusy.Returns(true);

        _adds.IsBusyChanged += Raise.Event();

        await Assert.That(browser.IsBusy).IsTrue();
    }

    [Test]
    public async Task AfterDisposing_ItIgnoresTheBusyState()
    {
        _builder.Adds = _adds;
        var browser = _builder.Build();
        browser.Dispose();
        _adds.IsBusy.Returns(true);

        _adds.IsBusyChanged += Raise.Event();

        await Assert.That(browser.IsBusy).IsFalse();
    }
}