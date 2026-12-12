using System.Globalization;
using System.Net;

using QMM.Core.GitHub.Models;

namespace QMM.Tests.Unit.GitHub.WhenReadingRelease;

public class ForRateLimit : ReleaseClientTestBase
{
    private static readonly DateTimeOffset Reset = new(2026, 11, 29, 13, 5, 0, TimeSpan.Zero);

    private static string ResetText => Reset.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);

    private void AnswerLimited(HttpStatusCode status, string remaining) =>
        Answer(status, configure: response =>
        {
            response.Headers.Add("X-RateLimit-Remaining", remaining);
            response.Headers.Add("X-RateLimit-Reset", Reset.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        });

    [Test]
    public async Task A403WithNothingRemaining_SaysWhenToTryAgain()
    {
        AnswerLimited(HttpStatusCode.Forbidden, "0");

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Error!.Kind).IsEqualTo(GitHubApiErrorKind.RateLimited);
        await Assert.That(lookup.Error.ResetAt).IsEqualTo(Reset);
        await Assert.That(lookup.Error.Message).IsEqualTo($"GitHub rate limit reached, try again after {ResetText}.");
    }

    [Test]
    public async Task A429_IsTheRateLimitToo()
    {
        AnswerLimited(HttpStatusCode.TooManyRequests, "10");

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Error!.Kind).IsEqualTo(GitHubApiErrorKind.RateLimited);
    }

    [Test]
    public async Task A403WithRequestsRemaining_IsAnotherHttpError()
    {
        AnswerLimited(HttpStatusCode.Forbidden, "42");

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Error!.Kind).IsEqualTo(GitHubApiErrorKind.HttpStatus);
        await Assert.That(lookup.Error.Message).IsEqualTo("GitHub answered HTTP 403 (Forbidden) for o/r.");
    }

    [Test]
    public async Task WithoutAResetTime_ItStillSaysTheLimitIsReached()
    {
        Answer(HttpStatusCode.TooManyRequests);

        var lookup = await Client.GetReleaseAsync("o", "r", null, GitHubReleaseChannel.Stable);

        await Assert.That(lookup.Error!.Message).IsEqualTo("GitHub rate limit reached, try again after a while.");
    }
}