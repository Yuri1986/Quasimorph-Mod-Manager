using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.GitHub.WhenTheReleaseHasNoArchive;

/// <summary>
/// Scenario S14, third part (spec "Pick the asset", acceptance test 27), against the local fake GitHub: a release
/// without archives offers the repository's source archive; when that holds only source code, the download fails
/// with the "needs building" explanation, the entry stays in the queue as failed, and nothing is installed.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldExplainThatTheSourceNeedsBuilding
{
    private const string Repository = "qmm-e2e/QM_E2E_Source";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task WhenItsSourceArchiveHasNoManifest()
    {
        using var github = new FakeGitHubServer();
        github.Publish(
            Repository,
            "v1.0.0",
            DateTimeOffset.UtcNow.AddDays(-1),
            new Dictionary<string, byte[]>(),
            FakeGitHubServer.Zip(new Dictionary<string, string> { ["qmm-e2e-QM_E2E_Source-1a2b3c/src/Mod.cs"] = "class Mod { }" }));
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        game.SetSetting("trustNoticeAcknowledged", true);
        var qmm = await machine.StartQmmAsync("--github-api", github.Address.AbsoluteUri);
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(0);

        await screens.AddToQueueAsync($"https://github.com/{Repository}");
        await screens.WaitForDialogAsync("source code archive");
        await screens.AnswerDialogAsync("Try source code");
        await qmm.WaitForAsync($"Queue.Entry.{Repository}");
        await screens.DownloadQueueAsync();

        var message = await screens.WaitForDialogAsync("needs building", TimeSpan.FromSeconds(60));
        await qmm.ClickAsync("Dialog.Button1");
        await Assert.That(message).Contains("modmanifest.json");
        // The failed tile is replaced in place, and AT-SPI doesn't always expose the new one's AutomationId; the
        // queue's notice says the same.
        await qmm.WaitUntilAsync(
            async () => (await qmm.ReadTextAsync("Queue.Notice")).Contains("1 failed and stay in the queue", StringComparison.Ordinal),
            "the queue to keep the failed entry");
        await Assert.That(Directory.EnumerateFileSystemEntries(game.ModsFolder)).IsEmpty();
    }
}