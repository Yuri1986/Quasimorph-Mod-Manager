using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenCheckingOneSourceKind;

public class ForGitHubChecker
{
    private static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly IGitHubReleaseClient _gitHub = Substitute.For<IGitHubReleaseClient>();
    private readonly GitHubUpdateChecker _checker;
    private readonly ModUpdateCheckState _state = new(StringComparer.Ordinal);

    public ForGitHubChecker()
    {
        _checker = new GitHubUpdateChecker(_gitHub, Substitute.For<IGitHubRateLimitPrompt>(), NullLogger<GitHubUpdateChecker>.Instance);
        _gitHub.GetReleaseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<GitHubReleaseChannel>(), Arg.Any<CancellationToken>()).Returns(call =>
            GitHubReleaseLookup.Found(new GitHubRelease(
                "v2", "v2", false, false, Baseline.AddDays(1), new Uri($"https://github.com/owner/{call.ArgAt<string>(1)}/releases/tag/v2"), null, [])));
    }

    private InstalledMod GitHub(string folder, string repo, bool pinned = false) =>
        _fixture.Mod(folder, folder, new GitHubModSource("owner", repo, "*.zip", "v1", Baseline, false, pinned));

    [Test]
    public async Task OnlyUnpinnedGitHubMods_AreAskedFor_OnceARepository()
    {
        var workshop = _fixture.Mod("1 Mod", "Mod1", new WorkshopModSource(1));

        await _checker.CheckAsync([GitHub("ModA", "Pack"), workshop, GitHub("ModB", "Pack"), GitHub("Held", "Held", pinned: true)], _state, CancellationToken.None);

        await _gitHub.Received(1).GetReleaseAsync("owner", "Pack", null, GitHubReleaseChannel.Stable, Arg.Any<CancellationToken>());
        await _gitHub.DidNotReceive().GetReleaseAsync(Arg.Any<string>(), "Held", Arg.Any<string?>(), Arg.Any<GitHubReleaseChannel>(), Arg.Any<CancellationToken>());
        var result = _state.ToResult([]);
        await Assert.That(result.Checked).IsEquivalentTo(["ModA", "ModB"]);
        await Assert.That(result.Versions["ModB"].Tag).IsEqualTo("v2");
    }
}