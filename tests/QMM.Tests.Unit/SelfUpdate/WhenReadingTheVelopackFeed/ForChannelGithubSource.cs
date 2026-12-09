using System.Text;
using System.Text.Json;

using NSubstitute;

using QMM.App.SelfUpdate.Services;
using QMM.Core.Versioning.Services;

using Velopack.Logging;
using Velopack.Sources;

namespace QMM.Tests.Unit.SelfUpdate.WhenReadingTheVelopackFeed;

public class ForChannelGithubSource
{
    private const string Repository = "https://github.com/Yuri1986/Quasimorph-Mod-Manager";
    private readonly IFileDownloader _downloader = Substitute.For<IFileDownloader>();
    private readonly IVelopackLogger _logger = Substitute.For<IVelopackLogger>();
    private readonly List<string> _feedsRead = [];

    [Test]
    public async Task OnlyOfferedReleases_ReachTheFeed()
    {
        Lists("v1.1.0-dev.12", "v1.1.0-rc.1", "v1.1.0-dev.11", "v1.0.0");

        var feed = await Source(tag => !tag.Contains("-rc.", StringComparison.Ordinal)).GetReleaseFeed(_logger, null, "win-x64");

        await Assert.That(feed.Assets.Select(asset => asset.Version.ToString())).IsEquivalentTo(["1.1.0-dev.12", "1.1.0-dev.11", "1.0.0"]);
    }

    [Test]
    public async Task OneHundredReleasesAreListed_ButOnlyTheHighestThreeFeedsAreRead()
    {
        // A stable release behind more developer builds than Velopack's own source would ever see (ten).
        Lists([.. Enumerable.Range(1, 15).Reverse().Select(n => $"v1.0.1-dev.{n}"), "v1.0.0"]);

        await Source(tag => !tag.Contains('-', StringComparison.Ordinal)).GetReleaseFeed(_logger, null, "win-x64");

        await _downloader.Received(1).DownloadString(
            "https://api.github.com/repos/Yuri1986/Quasimorph-Mod-Manager/releases?per_page=100&page=1",
            Arg.Any<IDictionary<string, string>?>(),
            Arg.Any<double>());
        await Assert.That(_feedsRead).IsEquivalentTo(["v1.0.0"]);
    }

    [Test]
    public async Task TheFeedsRead_AreTheHighestVersions()
    {
        Lists("v1.0.1-dev.10", "v1.0.1-dev.9", "v1.0.1-dev.2", "v1.0.1-dev.1");

        await Source(_ => true).GetReleaseFeed(_logger, null, "win-x64");

        await Assert.That(_feedsRead).IsEquivalentTo(["v1.0.1-dev.10", "v1.0.1-dev.9", "v1.0.1-dev.2"]);
    }

    [Test]
    public async Task TagsThatAreNoVersion_AreLeftOut()
    {
        Lists("vnext", "v1.0.1-dev.2", "nightly", "v1.0.0");

        await Source(_ => true).GetReleaseFeed(_logger, null, "win-x64");

        await Assert.That(_feedsRead).IsEquivalentTo(["v1.0.1-dev.2", "v1.0.0"]);
    }

    [Test]
    public async Task AChannelWithoutOfferedReleases_IsReportedEmpty_AndReadsNoFeed()
    {
        Lists("v1.1.0-dev.2", "v1.1.0-dev.1");
        var source = Source(tag => !tag.Contains('-', StringComparison.Ordinal));

        var feed = await source.GetReleaseFeed(_logger, null, "win-x64");

        await Assert.That(feed.Assets).IsEmpty();
        await Assert.That(source.FoundNoOfferedRelease).IsTrue();
        await Assert.That(_feedsRead).IsEmpty();
    }

    [Test]
    public async Task AChannelWithOfferedReleases_IsNotReportedEmpty()
    {
        Lists("v1.1.0-dev.2", "v1.0.0");
        var source = Source(tag => !tag.Contains('-', StringComparison.Ordinal));

        await source.GetReleaseFeed(_logger, null, "win-x64");

        await Assert.That(source.FoundNoOfferedRelease).IsFalse();
    }

    [Test]
    public async Task BeforeAnyListing_TheChannelIsNotReportedEmpty()
    {
        var source = Source(_ => true);

        await Assert.That(source.FoundNoOfferedRelease).IsFalse();
    }

    private ChannelGithubSource Source(Func<string, bool> offers) =>
        new(Repository, accessToken: null, tags => [.. tags.Where(offers)], new SemanticVersionComparer(), _downloader);

    private void Lists(params string[] tags)
    {
        var releases = tags.Select((tag, index) => new
        {
            tag_name = tag,
            name = "QMM " + tag[1..],
            draft = false,
            prerelease = tag.Contains('-', StringComparison.Ordinal),
            published_at = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc).AddHours(-index),
            assets = new[]
            {
                new
                {
                    url = $"https://api.github.com/assets/{tag}",
                    browser_download_url = $"{Repository}/releases/download/{tag}/releases.win-x64.json",
                    name = "releases.win-x64.json",
                    content_type = "application/json",
                },
            },
        });
        _downloader.DownloadString(default!, default, default).ReturnsForAnyArgs(JsonSerializer.Serialize(releases));
        _downloader.DownloadBytes(default!, default, default).ReturnsForAnyArgs(call =>
        {
            var url = call.ArgAt<string>(0);
            var tag = url.Split('/')[^2];
            _feedsRead.Add(tag);
            var version = tag[1..];
            return Encoding.UTF8.GetBytes($$"""
                {"Assets":[{"PackageId":"QuasimorphModManager","Version":"{{version}}","Type":"Full",
                "FileName":"QuasimorphModManager-{{version}}-win-x64-full.nupkg","SHA1":"00","SHA256":"00","Size":1}]}
                """);
        });
    }
}