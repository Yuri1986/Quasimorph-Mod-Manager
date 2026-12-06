using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenStartingProcess;

public class ForExitingProcess : ProcessTestBase
{
    [Test]
    public async Task WaitingReturnsTheExitCode_InTheWorkingFolder()
    {
        var marker = Path.Combine(Folder, "here.txt");
        var request = OperatingSystem.IsWindows()
            ? new ProcessRequest("cmd", ["/c", "echo %QMM_TEST_VALUE%> here.txt& exit /b 3"], Folder, TestEnvironment())
            : new ProcessRequest("sh", ["-c", "echo $QMM_TEST_VALUE > here.txt; exit 3"], Folder, TestEnvironment());

        using var started = await new SystemProcessStarter().StartAsync(request, CancellationToken.None);
        var exitCode = await started.WaitForExitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(20));

        await Assert.That(exitCode).IsEqualTo(3);
        await Assert.That((await File.ReadAllTextAsync(marker)).Trim()).IsEqualTo("hello");
    }

    [Test]
    public async Task AMissingExecutableThrowsProcessStartException()
    {
        var request = new ProcessRequest($"qmm-missing-{Guid.NewGuid():N}", []);

        await Assert.That(() => new SystemProcessStarter().StartAsync(request, CancellationToken.None))
            .Throws<ProcessStartException>();
    }

    private static Dictionary<string, string?> TestEnvironment() => new() { ["QMM_TEST_VALUE"] = "hello" };
}