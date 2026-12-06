using QMM.Core.Processes.Models;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenStartingProcess;

public class ForDisposedHandle : ProcessTestBase
{
    [Test]
    public async Task TheProcessKeepsRunning()
    {
        var marker = Path.Combine(Folder, "finished.txt");
        // The marker is a relative name in the working folder: cmd doesn't understand the escaped quotes an absolute
        // path would need.
        var request = OperatingSystem.IsWindows()
            ? new ProcessRequest("cmd", ["/c", "ping -n 3 127.0.0.1 >nul & echo done> finished.txt"], Folder)
            : new ProcessRequest("sh", ["-c", "sleep 2; echo done > finished.txt"], Folder);

        var started = await new SystemProcessStarter().StartAsync(request, CancellationToken.None);
        started.Dispose();

        await Assert.That(File.Exists(marker)).IsFalse();
        await Assert.That(await WaitForFileAsync(marker, TimeSpan.FromSeconds(20))).IsTrue();
    }
}