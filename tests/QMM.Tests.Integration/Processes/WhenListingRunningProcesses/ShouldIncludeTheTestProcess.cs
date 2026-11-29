using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenListingRunningProcesses;

public class ShouldIncludeTheTestProcess
{
    [Test]
    public async Task WithItsIdAndName()
    {
        using var current = System.Diagnostics.Process.GetCurrentProcess();

        var processes = new SystemRunningProcessList().GetProcesses();

        await Assert.That(processes.Any(p => p.Id == current.Id && p.Name == current.ProcessName)).IsTrue();
    }
}