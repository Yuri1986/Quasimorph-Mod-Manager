using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.WorkshopBrowser.Services;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenRunningPageScript;

/// <summary>
/// Spec "In-page badges": the script runs after each navigation, then gets the installed and queued IDs, which are
/// pushed again after each queue or library change. A missing script leaves the browser working (spec test 13).
/// </summary>
public class ForHost
{
    private const string Script = "/* workshop.js */";

    private readonly FakeWorkshopScriptSource _source = new() { Script = Script };
    private readonly FakeDownloadQueue _queue = new();
    private readonly FakeInstalledWorkshopItems _installed = new();
    private readonly FakeLogger<WorkshopPageScriptHost> _logger = new();
    private readonly FakeWorkshopWebView _webView = new();

    [Test]
    public async Task ARun_RunsTheScript_ThenHandsItTheState()
    {
        _installed.With(3732022272);
        _queue.With(Entry(3842888790));
        using var host = CreateHost();
        host.Attach(_webView);

        await host.RunAsync();

        await Assert.That(_webView.Scripts).IsEquivalentTo(
        [
            Script,
            new WorkshopPageStateScript().Build(new WorkshopPageState([3732022272], [3842888790])),
        ]);
    }

    [Test]
    public async Task AMissingScript_RunsNothing_AndIsLoggedOnce()
    {
        _source.Script = null;
        using var host = CreateHost();
        host.Attach(_webView);

        await host.RunAsync();
        await host.RunAsync();

        await Assert.That(_webView.Scripts).IsEmpty();
        await Assert.That(_logger.Collector.GetSnapshot().Count(record => record.Level == LogLevel.Warning)).IsEqualTo(1);
    }

    [Test]
    public async Task AQueueChange_PushesTheState()
    {
        using var host = CreateHost();
        host.Attach(_webView);

        await _queue.AddAsync([Entry(3842888790)]);

        await Assert.That(_webView.Scripts.Single()).Contains("\"queued\":[\"3842888790\"]");
    }

    [Test]
    public async Task ALibraryChange_PushesTheState()
    {
        using var host = CreateHost();
        host.Attach(_webView);

        _installed.Set(3732022272);

        await Assert.That(_webView.Scripts.Single()).Contains("\"installed\":[\"3732022272\"]");
    }

    [Test]
    public async Task AfterDetaching_NothingRuns()
    {
        using var host = CreateHost();
        host.Attach(_webView);
        host.Detach();

        await host.RunAsync();
        _installed.Set(3732022272);

        await Assert.That(_webView.Scripts).IsEmpty();
    }

    private static QueueEntry Entry(ulong id) =>
        new(new WorkshopModSource(id), "Mod", null, DateTimeOffset.UnixEpoch);

    private WorkshopPageScriptHost CreateHost() =>
        new(
            _source,
            new WorkshopPageStateScript(),
            _queue,
            _installed,
            new ImmediateUiDispatcher(),
            new WorkshopScriptRunner(NullLogger<WorkshopScriptRunner>.Instance),
            _logger);
}