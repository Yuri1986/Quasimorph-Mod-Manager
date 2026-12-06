using QMM.Core.Processes.Models;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenStartingProcess;

public class ForDisposedHandle : ProcessTestBase
{
    [Test]
    public async Task TheProcessKeepsRunning()
    {
        var marker = Path.Combine(Folder, "finished.txt");
        var request = OperatingSystem.IsWindows()
            ? new ProcessRequest("cmd", ["/c", $"ping -n 3 127.0.0.1 >nul & echo done> \"{marker}\""])
            : new ProcessRequest("sh", ["-c", $"sleep 2; echo done > '{marker}'"]);

        var started = await new SystemProcessStarter().StartAsync(request, CancellationToken.None);
        started.Dispose();

        await Assert.That(File.Exists(marker)).IsFalse();
        await Assert.That(await WaitForFileAsync(marker, TimeSpan.FromSeconds(20))).IsTrue();
    }
}