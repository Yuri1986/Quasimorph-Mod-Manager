using Microsoft.Extensions.Time.Testing;

using QMM.Core.Processes.Services;
using QMM.Core.Shell.Models;
using QMM.Core.Shell.Services;
using QMM.Tests.Common.Processes.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Shell.WhenOpeningUrl;

public class ForOpenerStillRunning
{
    private readonly FakeTimeProvider _time = new();
    private readonly FakeProcessStarter _starter = new();

    [Test]
    public async Task TheCallReturns_AfterTheExitWait()
    {
        var opener = _starter.EnqueueRunning();
        var launcher = new ShellLauncher(
            new ShellOpener("xdg-open", ExitCodeIsReliable: true),
            new UrlOpener("xdg-open", LeadingArgument: null, ExitCodeIsReliable: true),
            new EarlyExitWatcher(_starter, _time), new FakeFileSystem(), ShellLauncherOptions.Default);

        var open = launcher.OpenUrlAsync(new Uri("https://example.com/"), CancellationToken.None);
        await Assert.That(open.IsCompleted).IsFalse();

        _time.Advance(ShellLauncherOptions.Default.ExitWait);

        await open.WaitAsync(TimeSpan.FromSeconds(10));
        await Assert.That(open.IsCompletedSuccessfully).IsTrue();
        await Assert.That(opener.IsDisposed).IsTrue();
    }

    [Test]
    public async Task AnOpenerThatExitsWithinTheWait_IsCheckedRightAway()
    {
        var opener = _starter.EnqueueRunning();
        var launcher = new ShellLauncher(
            new ShellOpener("xdg-open", ExitCodeIsReliable: true),
            new UrlOpener("xdg-open", LeadingArgument: null, ExitCodeIsReliable: true),
            new EarlyExitWatcher(_starter, _time), new FakeFileSystem(), ShellLauncherOptions.Default);

        var open = launcher.OpenUrlAsync(new Uri("https://example.com/"), CancellationToken.None);
        opener.Exit(0);

        // No time passes: the opener's exit ends the wait.
        await open.WaitAsync(TimeSpan.FromSeconds(10));
        await Assert.That(open.IsCompletedSuccessfully).IsTrue();
    }
}