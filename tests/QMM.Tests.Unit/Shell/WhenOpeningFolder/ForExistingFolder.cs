using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.Shell.Exceptions;

namespace QMM.Tests.Unit.Shell.WhenOpeningFolder;

public class ForExistingFolder : ShellLauncherTestBase
{
    [Test]
    public async Task RunsTheOsOpener_WithTheFullPath()
    {
        Starter.Enqueue(0);

        await Linux.OpenFolderAsync(Folder, CancellationToken.None);

        await Assert.That(Starter.Requests[0]).IsEquivalentTo(new ProcessRequest("xdg-open", [Folder]));
    }

    [Test]
    public async Task IgnoresExplorersExitCode()
    {
        Starter.Enqueue(1);

        await Windows.OpenFolderAsync(Folder, CancellationToken.None);

        await Assert.That(Starter.Requests[0].FileName).IsEqualTo("explorer");
    }

    [Test]
    public async Task ThrowsShellLaunch_WhenTheOpenerFails()
    {
        Starter.Enqueue(3);

        await Assert.That(() => Linux.OpenFolderAsync(Folder, CancellationToken.None)).Throws<ShellLaunchException>();
    }

    [Test]
    public async Task ThrowsShellLaunch_WhenTheOpenerIsMissing()
    {
        Starter.EnqueueFailure(new ProcessStartException("xdg-open not found"));

        await Assert.That(() => Linux.OpenFolderAsync(Folder, CancellationToken.None)).Throws<ShellLaunchException>();
    }
}