using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenRunningProcess;

public class ForMissingExecutable
{
    [Test]
    public async Task ThrowsProcessStartException()
    {
        var request = new ProcessRequest($"qmm-missing-{Guid.NewGuid():N}", []);

        await Assert.That(() => new SystemProcessRunner(TimeProvider.System, NullLogger<SystemProcessRunner>.Instance).RunAsync(request, null, CancellationToken.None))
            .Throws<ProcessStartException>();
    }
}