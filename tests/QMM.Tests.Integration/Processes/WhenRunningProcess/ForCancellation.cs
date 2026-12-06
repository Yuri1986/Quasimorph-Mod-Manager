using System.Diagnostics;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenRunningProcess;

public class ForCancellation
{
    [Test]
    public async Task KillsTheProcess_AndThrows()
    {
        var request = OperatingSystem.IsWindows()
            ? new ProcessRequest("ping", ["-n", "60", "127.0.0.1"])
            : new ProcessRequest("sleep", ["60"]);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var stopwatch = Stopwatch.StartNew();

        await Assert.That(() => new SystemProcessRunner(TimeProvider.System, NullLogger<SystemProcessRunner>.Instance).RunAsync(request, null, cancellation.Token))
            .Throws<OperationCanceledException>();

        await Assert.That(stopwatch.Elapsed).IsLessThan(TimeSpan.FromSeconds(30));
    }
}