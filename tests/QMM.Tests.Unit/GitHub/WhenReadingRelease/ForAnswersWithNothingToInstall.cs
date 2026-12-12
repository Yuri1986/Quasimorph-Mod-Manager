using System.Net;

using Microsoft.Extensions.Logging;

using QMM.Core.GitHub.Models;
using QMM.Tests.Common.GitHub.Services;

namespace QMM.Tests.Unit.GitHub.WhenReadingRelease;

/// <summary>
/// A lookup that fails although no request failed (a draft, an empty list, an empty answer) is logged here, once, as a
/// warning: its callers only pass the error on.
/// </summary>
public class ForAnswersWithNothingToInstall : ReleaseClientTestBase
{
    [Test]
    public async Task ADraftTag_IsNeverReturned_AndIsLoggedOnce()
    {
        Answer(HttpStatusCode.OK, new GitHubReleaseBuilder().Tag("v2").Draft().ToJson());

        var lookup = await Client.GetReleaseAsync("o", "r", "v2", GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Error!.Kind).IsEqualTo(GitHubApiErrorKind.NotFound);
        await Assert.That(Warnings()).IsEqualTo(1);
    }

    [Test]
    public async Task WithPrereleases_AnEmptyList_HasNoRelease_AndIsLoggedOnce()
    {
        Answer(HttpStatusCode.OK, "[]");

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.IncludingPrereleases);

        await Assert.That(lookup.Error!.Message).IsEqualTo("o/r has no published release.");
        await Assert.That(Warnings()).IsEqualTo(1);
    }

    [Test]
    public async Task AnEmptyAnswer_IsLoggedOnce()
    {
        Answer(HttpStatusCode.OK, "null");

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.IsSuccess).IsFalse();
        await Assert.That(Warnings()).IsEqualTo(1);
    }

    private int Warnings() => Logger.Collector.GetSnapshot().Count(entry => entry.Level == LogLevel.Warning);
}