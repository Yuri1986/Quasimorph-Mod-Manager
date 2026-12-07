using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenRunningProcess;

public class ForMissingWorkingFolder
{
    [Test]
    public async Task ThrowsProcessStartException()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"qmm-missing-{Guid.NewGuid():N}");
        var request = OperatingSystem.IsWindows()
            ? new ProcessRequest("cmd", ["/c", "exit 0"], folder)
            : new ProcessRequest("sh", ["-c", "exit 0"], folder);

        await Assert.That(() => new SystemProcessRunner(TimeProvider.System, NullLogger<SystemProcessRunner>.Instance).RunAsync(request, null, CancellationToken.None))
            .Throws<ProcessStartException>();
    }
}