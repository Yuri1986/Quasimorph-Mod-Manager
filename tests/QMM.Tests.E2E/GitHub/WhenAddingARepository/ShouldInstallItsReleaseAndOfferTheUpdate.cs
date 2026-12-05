using System.Text.Json.Nodes;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.GitHub.WhenAddingARepository;

/// <summary>
/// Scenario S14, first part (spec "From GitHub", acceptance test 25), against a local fake of GitHub's API
/// (<c>--github-api</c>): a repository URL is queued with the GitHub icon, Download and install shows the one-time trust
/// notice and installs the release's archive as <c>mods/&lt;UniqueModName&gt;</c> with source <c>github</c>; once a
/// newer release with another tag is out, the next start's update dialog offers it and Update all installs it.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldInstallItsReleaseAndOfferTheUpdate
{
    private const string Repository = "qmm-e2e/QM_E2E_One";
    private const string UniqueModName = "QMM_E2E_GitHubOne";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task AtTheNextStart()
    {
        using var github = new FakeGitHubServer();
        github.Publish(Repository, "v1.0.0", DateTimeOffset.UtcNow.AddDays(-2), new Dictionary<string, byte[]>
        {
            ["QM_E2E_One-1.0.0.zip"] = FakeGitHubServer.ModZip("QM_E2E_One", UniqueModName, "1.0.0"),
        });
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        var qmm = await machine.StartQmmAsync("--github-api", github.Address.AbsoluteUri);
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(0);

        await screens.AddToQueueAsync($"https://github.com/{Repository}");
        await qmm.WaitForAsync($"Queue.Entry.{Repository}");
        await qmm.WaitForAsync("Queue.Entry.GitHubIcon");
        await screens.DownloadQueueAsync();
        await screens.WaitForDialogAsync("Install mods only from sources you trust");
        await screens.AnswerDialogAsync("Continue");

        var version = Path.Combine(game.ModsFolder, UniqueModName, "version.txt");
        await qmm.WaitUntilAsync(() => Task.FromResult(File.Exists(version)), $"the release to be installed as mods/{UniqueModName}");
        await qmm.WaitGoneAsync($"Queue.Entry.{Repository}");
        await Assert.That(File.ReadAllText(version)).IsEqualTo("1.0.0");
        var state = JsonNode.Parse(File.ReadAllText(Path.Combine(game.AppDataFolder, "state.json")))!.ToJsonString();
        await Assert.That(state).Contains("\"github\"");
        await Assert.That(game.ReadModPrefs().Order).Contains(UniqueModName);

        github.Publish(Repository, "v1.1.0", DateTimeOffset.UtcNow.AddDays(-1), new Dictionary<string, byte[]>
        {
            ["QM_E2E_One-1.1.0.zip"] = FakeGitHubServer.ModZip("QM_E2E_One", UniqueModName, "1.1.0"),
        });
        await screens.ExitAsync();
        game.SetSetting("checkModUpdatesOnStartup", true);
        qmm = await machine.StartQmmAsync("--github-api", github.Address.AbsoluteUri);

        await qmm.WaitForAsync("ModUpdates.List", TimeSpan.FromSeconds(60));
        await qmm.ClickAsync("ModUpdates.UpdateAll");
        await qmm.WaitUntilAsync(
            () => Task.FromResult(game.TryReadModFile(Path.Combine(UniqueModName, "version.txt")) == "1.1.0"),
            "Update all to install the newer release",
            TimeSpan.FromSeconds(60));
    }
}