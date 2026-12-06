using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenRunningProcess;

public class ForWorkingFolderAndEnvironment
{
    [Test]
    public async Task PassesBoth()
    {
        var folder = Directory.CreateTempSubdirectory("qmm-it-process-");
        try
        {
            var lines = new List<ProcessOutputLine>();
            var environment = new Dictionary<string, string?> { ["QMM_TEST_VALUE"] = "hello" };
            var request = OperatingSystem.IsWindows()
                ? new ProcessRequest("cmd", ["/c", "cd& echo %QMM_TEST_VALUE%"], folder.FullName, environment)
                : new ProcessRequest("sh", ["-c", "pwd -P; echo $QMM_TEST_VALUE"], folder.FullName, environment);

            var exitCode = await new SystemProcessRunner(TimeProvider.System, NullLogger<SystemProcessRunner>.Instance).RunAsync(request, lines.Add, CancellationToken.None);

            var output = lines.Select(l => l.Text.Trim()).ToList();
            await Assert.That(exitCode).IsEqualTo(0);
            await Assert.That(output).Contains("hello");
            await Assert.That(Path.GetFileName(output[0])).IsEqualTo(folder.Name);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}