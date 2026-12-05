using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.GitHub.WhenTheReleaseHasSeveralArchives;

/// <summary>
/// Scenario S14, second part (spec "Pick the asset", acceptance test 26), against the local fake GitHub: a release with
/// two archives asks which one when the repository is added, and the update to the next release takes the same kind
/// of file by the remembered pattern without asking again.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldAskOnceAndRememberTheChoice
{
    private const string Repository = "qmm-e2e/QM_E2E_Two";
    private const string UniqueModName = "QMM_E2E_GitHubTwo";

    [Test]
    [Explicit]
    [Category("E2E")]
    public async Task ForTheNextUpdate()
    {
        using var github = new FakeGitHubServer();
        github.Publish(Repository, "v1.0.0", DateTimeOffset.UtcNow.AddDays(-2), Assets("1.0.0"));
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        game.SetSetting("trustNoticeAcknowledged", true);
        var qmm = await machine.StartQmmAsync("--github-api", github.Address.AbsoluteUri);
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(0);

        await screens.AddToQueueAsync($"https://github.com/{Repository}");
        await qmm.SelectRowAsync("AssetPicker.Asset.Two-Release-1.0.0.zip");
        await qmm.WaitUntilAsync(() => qmm.IsEnabledAsync("AssetPicker.Choose"), "Choose to be enabled");
        await qmm.ClickAsync("AssetPicker.Choose");
        await qmm.WaitForAsync($"Queue.Entry.{Repository}");
        await screens.DownloadQueueAsync();
        var version = Path.Combine(game.ModsFolder, UniqueModName, "version.txt");
        await qmm.WaitUntilAsync(() => Task.FromResult(File.Exists(version)), "the chosen archive to be installed");
        await Assert.That(File.ReadAllText(version)).IsEqualTo("release 1.0.0");
        await qmm.WaitUntilAsync(
            () => Task.FromResult(game.StateContains("Two-Release-*.zip")),
            "state.json to remember the chosen file's pattern");

        github.Publish(Repository, "v1.1.0", DateTimeOffset.UtcNow.AddDays(-1), Assets("1.1.0"));
        await qmm.ClickAsync("TopBar.Updates");
        await qmm.WaitForAsync("ModUpdates.List", TimeSpan.FromSeconds(60));
        await qmm.ClickAsync("ModUpdates.UpdateAll");
        await qmm.WaitUntilAsync(
            async () => !await qmm.ExistsAsync("AssetPicker.List") ? game.TryReadModFile(Path.Combine(UniqueModName, "version.txt")) == "release 1.1.0" : throw new InvalidOperationException("The update asked for the file again."),
            "the update to install the newer release archive by the remembered pattern",
            TimeSpan.FromSeconds(60));
    }

    private static Dictionary<string, byte[]> Assets(string version) => new()
    {
        [$"Two-Release-{version}.zip"] = FakeGitHubServer.ModZip("QM_E2E_Two", UniqueModName, $"release {version}"),
        [$"Two-Debug-{version}.zip"] = FakeGitHubServer.ModZip("QM_E2E_Two", UniqueModName, $"debug {version}"),
    };
}