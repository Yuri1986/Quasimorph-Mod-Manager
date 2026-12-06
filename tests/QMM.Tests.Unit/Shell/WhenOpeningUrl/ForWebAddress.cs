using QMM.Core.Processes.Models;

namespace QMM.Tests.Unit.Shell.WhenOpeningUrl;

public class ForWebAddress : ShellLauncherTestBase
{
    [Test]
    [Arguments("https://steamcommunity.com/sharedfiles/filedetails/?id=3291766133")]
    [Arguments("http://example.com/")]
    [Arguments("steam://url/CommunityFilePage/3291766133")]
    public async Task RunsTheOsOpener_WithTheAddress(string address)
    {
        Starter.Enqueue(0);

        await Linux.OpenUrlAsync(new Uri(address), CancellationToken.None);

        await Assert.That(Starter.Requests[0]).IsEquivalentTo(new ProcessRequest("xdg-open", [address]));
    }
}