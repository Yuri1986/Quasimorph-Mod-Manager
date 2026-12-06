using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;
using QMM.Core.Shell.Models;
using QMM.Core.Shell.Services;
using QMM.Platform.Linux.Shell.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Shell.WhenOpeningUrl;

public class ForOpenerStillRunning
{
    private readonly FakeTimeProvider _time = new();
    private readonly IProcessRunner _runner = Substitute.For<IProcessRunner>();

    public ForOpenerStillRunning()
    {
        _runner.RunAsync(Arg.Any<ProcessRequest>(), Arg.Any<Action<ProcessOutputLine>?>(), Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<int>().Task);
    }

    [Test]
    public async Task TheCallReturns_AfterTheExitWait()
    {
        var launcher = new ShellLauncher(
            new LinuxShellOpenCommandFactory(), _runner, new FakeFileSystem(), ShellLauncherOptions.Default, _time);

        var open = launcher.OpenUrlAsync(new Uri("https://example.com/"), CancellationToken.None);
        await Assert.That(open.IsCompleted).IsFalse();

        _time.Advance(ShellLauncherOptions.Default.ExitWait);

        await open.WaitAsync(TimeSpan.FromSeconds(10));
        await Assert.That(open.IsCompletedSuccessfully).IsTrue();
    }
}