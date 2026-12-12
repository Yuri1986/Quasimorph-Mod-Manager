using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Library.Models;
using QMM.Core.Queue.Models;
using QMM.Tests.Common.Archives.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.GitHub.WhenResolvingQueueCandidates;

public class ForRepositories
{
    private readonly IGitHubReleaseClient _client = Substitute.For<IGitHubReleaseClient>();
    private readonly ScriptedGitHubChoices _choices = new();
    private readonly GitHubQueueCandidateResolver _resolver;

    public ForRepositories()
    {
        _resolver = new GitHubQueueCandidateResolver(
            _client,
            new GitHubTargetChooser(new GitHubAssetSelector(new ArchiveExtractorBuilder().Build()), _choices),
            new FakeClock(),
            NullLogger<GitHubQueueCandidateResolver>.Instance);
    }

    private static ClassifiedInput Input(string owner, string repository, string? tag = null) => new(
        $"https://github.com/{owner}/{repository}",
        ModInputKind.GitHub,
        GitHub: new GitHubRepositoryReference(owner, repository, tag));

    private void Release(GitHubReleaseBuilder release) =>
        _client.GetReleaseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<GitHubReleaseChannel>(), Arg.Any<CancellationToken>())
            .Returns(GitHubReleaseLookup.Found(release.Build()));

    [Test]
    public async Task AcceptanceTestTwentyFive_ARepositoryWithOneArchive_IsQueuedWithTagAssetAndDate()
    {
        var published = new DateTimeOffset(2026, 8, 29, 1, 2, 3, TimeSpan.Zero);
        Release(new GitHubReleaseBuilder().Tag("v1.5.2").PublishedAt(published).Assets("QM_SortToTabs_1.5.2.zip"));

        var result = await _resolver.ResolveAsync([Input("NBKRedSpy", "QM_SortToTabs")]);

        var entry = result.Entries.Single();
        await Assert.That(entry.Source).IsEqualTo(new GitHubModSource(
            "NBKRedSpy", "QM_SortToTabs", "QM_SortToTabs_*.zip", "v1.5.2", published, IncludePrerelease: false, Pinned: false));
        await Assert.That(entry.Title).IsEqualTo("QM_SortToTabs");
        await Assert.That(entry.AssetName).IsEqualTo("QM_SortToTabs_1.5.2.zip");
        await Assert.That(entry.AddedAt).IsEqualTo(FakeClock.DefaultStart);
        await Assert.That(entry.Key).IsEqualTo("GITHUB:NBKREDSPY/QM_SORTTOTABS");
        await _client.Received(1).GetReleaseAsync("NBKRedSpy", "QM_SortToTabs", null, GitHubReleaseChannel.Stable, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AcceptanceTestTwentyEight_AReleaseUrl_IsReadByItsTag_AndPinned()
    {
        Release(new GitHubReleaseBuilder().Tag("v1.4.0").Assets("Mod.zip"));

        var result = await _resolver.ResolveAsync([Input("o", "r", "v1.4.0")]);

        await Assert.That(((GitHubModSource)result.Entries.Single().Source).Pinned).IsTrue();
        await _client.Received(1).GetReleaseAsync("o", "r", "v1.4.0", GitHubReleaseChannel.Stable, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AcceptanceTestTwentySix_SeveralArchives_AskOnce_AndThePatternIsRemembered()
    {
        Release(new GitHubReleaseBuilder().Assets("Mod-1.0-windows.zip", "Mod-1.0-linux.tar.gz"));
        _choices.ChooseAsset = candidates => candidates[1];

        var result = await _resolver.ResolveAsync([Input("o", "r")]);

        await Assert.That(_choices.AssetQuestions.Count).IsEqualTo(1);
        await Assert.That(((GitHubModSource)result.Entries.Single().Source).AssetPattern).IsEqualTo("Mod-*-linux.tar.gz");
        await Assert.That(result.Entries.Single().AssetName).IsEqualTo("Mod-1.0-linux.tar.gz");
    }

    [Test]
    public async Task ACancelledAssetChoice_RejectsTheRepository()
    {
        Release(new GitHubReleaseBuilder().Assets("a.zip", "b.zip"));

        var result = await _resolver.ResolveAsync([Input("o", "r")]);

        await Assert.That(result.Entries).IsEmpty();
        await Assert.That(result.Rejected.Single().Reason).IsEqualTo(GitHubQueueCandidateResolver.NoAssetChosenReason);
    }

    [Test]
    public async Task AcceptanceTestTwentySeven_NoArchive_OffersTheSourceArchive()
    {
        Release(new GitHubReleaseBuilder().Tag("v1"));
        _choices.AcceptZipball = true;

        var result = await _resolver.ResolveAsync([Input("o", "r")]);

        await Assert.That(_choices.ZipballQuestions).IsEquivalentTo(["o/r"]);
        await Assert.That(((GitHubModSource)result.Entries.Single().Source).AssetPattern).IsEqualTo(GitHubAssetSelector.ZipballPattern);
        await Assert.That(result.Entries.Single().AssetName).IsEqualTo(GitHubTargetChooser.ZipballDisplayName);
    }

    [Test]
    public async Task ADeclinedSourceArchive_RejectsTheRepository()
    {
        Release(new GitHubReleaseBuilder());

        var result = await _resolver.ResolveAsync([Input("o", "r")]);

        await Assert.That(result.Rejected.Single().Reason).IsEqualTo(GitHubQueueCandidateResolver.NoArchiveReason);
    }

    [Test]
    public async Task AGitHubError_RejectsTheRepository_WithItsMessage()
    {
        _client.GetReleaseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<GitHubReleaseChannel>(), Arg.Any<CancellationToken>())
            .Returns(GitHubReleaseLookup.Failed(new GitHubApiError(GitHubApiErrorKind.RateLimited, "GitHub rate limit reached, try again after 14:05.")));

        var result = await _resolver.ResolveAsync([Input("o", "r")]);

        await Assert.That(result.Rejected.Single()).IsEqualTo(new RejectedInput("https://github.com/o/r", "GitHub rate limit reached, try again after 14:05."));
    }

    [Test]
    public async Task TheSameRepositoryTwice_IsAskedAboutOnce()
    {
        Release(new GitHubReleaseBuilder().Assets("Mod.zip"));

        var result = await _resolver.ResolveAsync([Input("o", "r"), Input("O", "R")]);

        await Assert.That(result.Entries.Count).IsEqualTo(1);
        await _client.ReceivedWithAnyArgs(1).GetReleaseAsync(default!, default!, default, default, default);
    }
}