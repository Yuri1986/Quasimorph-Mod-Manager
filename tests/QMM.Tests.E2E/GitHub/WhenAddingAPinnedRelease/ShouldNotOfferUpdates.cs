using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.GitHub.WhenAddingAPinnedRelease;

/// <summary>
/// Scenario S14, fourth part (spec "From GitHub", acceptance test 28), against the local fake GitHub: a
/// <c>.../releases/tag/&lt;tag&gt;</c> URL installs that release, pinned, and a newer release isn't offered: the top
/// bar's Updates says every mod is up to date and the mod keeps its version.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldNotOfferUpdates
{
    private const string Repository = "qmm-e2e/QM_E2E_Pinned";
    private const string UniqueModName = "QMM_E2E_GitHubPinned";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task ForANewerRelease()
    {
        using var github = new FakeGitHubServer();
        github.Publish(Repository, "v1.0.0", DateTimeOffset.UtcNow.AddDays(-2), new Dictionary<string, byte[]>
        {
            ["Pinned-1.0.0.zip"] = FakeGitHubServer.ModZip("QM_E2E_Pinned", UniqueModName, "1.0.0"),
        });
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        game.SetSetting("trustNoticeAcknowledged", true);
        var qmm = await machine.StartQmmAsync("--github-api", github.Address.AbsoluteUri);
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(0);

        await screens.AddToQueueAsync($"https://github.com/{Repository}/releases/tag/v1.0.0");
        await qmm.WaitForAsync($"Queue.Entry.{Repository}");
        await screens.DownloadQueueAsync();
        var version = Path.Combine(game.ModsFolder, UniqueModName, "version.txt");
        await qmm.WaitUntilAsync(() => Task.FromResult(File.Exists(version)), "the pinned release to be installed");

        github.Publish(Repository, "v1.1.0", DateTimeOffset.UtcNow.AddDays(-1), new Dictionary<string, byte[]>
        {
            ["Pinned-1.1.0.zip"] = FakeGitHubServer.ModZip("QM_E2E_Pinned", UniqueModName, "1.1.0"),
        });
        await qmm.ClickAsync("TopBar.Updates");
        await screens.WaitForDialogAsync("up to date", TimeSpan.FromSeconds(60));
        await qmm.ClickAsync("Dialog.Button1");

        await Assert.That(File.ReadAllText(version)).IsEqualTo("1.0.0");
        await Assert.That(github.Requests.Any(path => path.EndsWith("/releases/latest", StringComparison.Ordinal)))
            .IsFalse().Because("a pinned mod isn't checked for updates");
    }
}