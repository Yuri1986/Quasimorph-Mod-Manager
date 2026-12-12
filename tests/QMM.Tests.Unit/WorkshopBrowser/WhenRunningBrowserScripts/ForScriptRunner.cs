using System.Runtime.InteropServices;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.App.WorkshopBrowser.Abstractions;
using QMM.App.WorkshopBrowser.Services;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenRunningBrowserScripts;

/// <summary>
/// The browser's scripts run in pages that may already be gone: the engine's failures for that are logged at Debug
/// level and answer "didn't run"; other failures reach the caller. Work started by page events is awaited here and its
/// failure logged as an error.
/// </summary>
public class ForScriptRunner
{
    private readonly FakeLogger<WorkshopScriptRunner> _logger = new();
    private readonly IWorkshopWebView _webView = Substitute.For<IWorkshopWebView>();

    // Each test gets new exceptions (TUnit calls each function per test).
    public static IEnumerable<Func<Exception>> PageGoneFailures() =>
    [
        () => new InvalidOperationException("gone"),
        () => new OperationCanceledException(),
        () => new COMException("gone"),
    ];

    [Test]
    public async Task AScript_RunsInThePage()
    {
        var webView = new FakeWorkshopWebView();

        var ran = await CreateRunner().TryRunAsync(webView, "/* script */", "URL watcher script");

        await Assert.That(ran).IsTrue();
        await Assert.That(webView.Scripts).IsEquivalentTo(["/* script */"]);
        await Assert.That(_logger.Collector.GetSnapshot()).IsEmpty();
    }

    [Test]
    [MethodDataSource(nameof(PageGoneFailures))]
    public async Task APageThatWentAway_IsLoggedAtDebugLevel_AndDidNotRun(Exception exception)
    {
        _webView.RunScriptAsync(Arg.Any<string>()).ThrowsAsync(exception);

        var ran = await CreateRunner().TryRunAsync(_webView, "/* script */", "URL watcher script");

        await Assert.That(ran).IsFalse();
        var record = _logger.Collector.GetSnapshot().Single();
        await Assert.That(record.Level).IsEqualTo(LogLevel.Debug);
        await Assert.That(record.Message).IsEqualTo("The URL watcher script didn't run");
        await Assert.That(record.Exception).IsSameReferenceAs(exception);
    }

    [Test]
    public async Task AnotherFailure_ReachesTheCaller()
    {
        _webView.RunScriptAsync(Arg.Any<string>()).ThrowsAsync(new ArgumentException("bad script"));

        await Assert.That(() => CreateRunner().TryRunAsync(_webView, "/* script */", "Workshop page script"))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task AFailedObservedTask_IsLoggedAsAnError()
    {
        var failure = new InvalidOperationException("broke");

        CreateRunner().Observe(Task.FromException(failure), "add a Workshop item to the queue");

        var record = _logger.Collector.GetSnapshot().Single();
        await Assert.That(record.Level).IsEqualTo(LogLevel.Error);
        await Assert.That(record.Exception).IsSameReferenceAs(failure);
        await Assert.That(record.Message).IsEqualTo("The Workshop browser couldn't add a Workshop item to the queue");
    }

    [Test]
    public async Task ASucceededObservedTask_LogsNothing()
    {
        CreateRunner().Observe(Task.CompletedTask, "watch the page address");

        await Assert.That(_logger.Collector.GetSnapshot()).IsEmpty();
    }

    private WorkshopScriptRunner CreateRunner() => new(_logger);
}