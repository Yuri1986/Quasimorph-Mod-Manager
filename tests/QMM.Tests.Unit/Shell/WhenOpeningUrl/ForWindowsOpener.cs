using QMM.Core.Processes.Models;

namespace QMM.Tests.Unit.Shell.WhenOpeningUrl;

// Explorer splits its command line at "," and "=", so a Workshop page (…/filedetails/?id=<id>) opened through it showed
// the Documents folder instead of the page.
public class ForWindowsOpener : ShellLauncherTestBase
{
    [Test]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=3291766133")]
    [Arguments("https://github.com/NBKRedSpy/QM_SortToTabs")]
    [Arguments("steam://url/CommunityFilePage/3291766133")]
    public async Task RunsTheUrlProtocolHandler_NotExplorer(string address)
    {
        Starter.Enqueue(0);

        await Windows.OpenUrlAsync(new Uri(address), CancellationToken.None);

        await Assert.That(Starter.Requests[0])
            .IsEquivalentTo(new ProcessRequest("rundll32", ["url.dll,FileProtocolHandler", address]));
    }

    [Test]
    public async Task IgnoresTheHandlersExitCode()
    {
        Starter.Enqueue(1);

        await Windows.OpenUrlAsync(new Uri("https://example.com/"), CancellationToken.None);

        await Assert.That(Starter.Requests[0].FileName).IsEqualTo("rundll32");
    }
}