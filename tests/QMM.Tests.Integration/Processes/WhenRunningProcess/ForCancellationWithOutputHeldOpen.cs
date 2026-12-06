using System.Diagnostics;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Processes.Models;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenRunningProcess;

public class ForCancellationWithOutputHeldOpen : ProcessTestBase
{
    [Test]
    public async Task StopsWaitingWithinTheBound_AndThrows()
    {
        Skip.When(OperatingSystem.IsWindows(), "Uses a POSIX shell to leave a process outside the killed tree.");

        // The subshell's sleep is orphaned, so killing the tree misses it, and it keeps the output pipes open.
        var request = new ProcessRequest("sh", ["-c", $"(sleep 60 & echo $! > '{PidFile}'); sleep 60"]);
        using var cancellation = new CancellationTokenSource();
        var runner = new SystemProcessRunner(TimeProvider.System, NullLogger<SystemProcessRunner>.Instance);
        var run = runner.RunAsync(request, null, cancellation.Token);
        await Assert.That(await WaitForFileAsync(PidFile, TimeSpan.FromSeconds(10))).IsTrue();

        var stopwatch = Stopwatch.StartNew();
        await cancellation.CancelAsync();

        await Assert.That(() => run).Throws<OperationCanceledException>();
        await Assert.That(stopwatch.Elapsed).IsLessThan(TimeSpan.FromSeconds(20));
    }
}