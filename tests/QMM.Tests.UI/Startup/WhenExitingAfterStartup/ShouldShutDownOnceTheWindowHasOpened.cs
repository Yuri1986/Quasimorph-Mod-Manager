using Avalonia.Controls;

using QMM.App.Startup.Services;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Lifetime.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.UI.Startup.WhenExitingAfterStartup;

// --exit-after-startup (the smoke tests): the shutdown goes through the UI dispatcher, after the window has opened.
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShutDownOnceTheWindowHasOpened
{
    private readonly HeadlessSession _session;

    public ShouldShutDownOnceTheWindowHasOpened(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task ThroughTheDispatcher()
    {
        var (beforeOpening, queuedAfterOpening, afterRunning) = await _session.Dispatch(() =>
        {
            var lifetime = new RecordingLifetime();
            var dispatcher = new QueuedUiDispatcher();
            var window = new Window();
            new ExitAfterStartupBehavior(lifetime, dispatcher).Attach(window);
            var before = lifetime.ShutdownCalls.Count;

            window.Show();
            var queued = dispatcher.QueuedCount;
            dispatcher.RunQueued();
            window.Close();
            return (before, queued, lifetime.ShutdownCalls.ToList());
        });

        await Assert.That(beforeOpening).IsEqualTo(0);
        await Assert.That(queuedAfterOpening).IsEqualTo(1);
        await Assert.That(afterRunning).IsEquivalentTo([0]);
    }
}