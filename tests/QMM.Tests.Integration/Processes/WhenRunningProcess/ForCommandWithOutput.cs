using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenRunningProcess;

public class ForCommandWithOutput
{
    [Test]
    public async Task StreamsStdoutAndStderrLines_AndReturnsTheExitCode()
    {
        var lines = new List<ProcessOutputLine>();
        var request = OperatingSystem.IsWindows()
            ? new ProcessRequest("cmd", ["/c", "echo first& echo second& echo problem 1>&2& exit /b 3"])
            : new ProcessRequest("sh", ["-c", "echo first; echo second; echo problem >&2; exit 3"]);

        var exitCode = await new SystemProcessRunner(TimeProvider.System, NullLogger<SystemProcessRunner>.Instance).RunAsync(request, lines.Add, CancellationToken.None);

        await Assert.That(exitCode).IsEqualTo(3);
        await Assert.That(lines.Where(l => l.Stream == ProcessOutputStream.StandardOutput).Select(l => l.Text.Trim()))
            .IsEquivalentTo(["first", "second"]);
        await Assert.That(lines.Where(l => l.Stream == ProcessOutputStream.StandardError).Select(l => l.Text.Trim()))
            .IsEquivalentTo(["problem"]);
    }
}