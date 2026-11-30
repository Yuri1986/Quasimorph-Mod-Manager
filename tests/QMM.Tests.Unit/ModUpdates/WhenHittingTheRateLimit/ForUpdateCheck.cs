using NSubstitute;

using QMM.Core.GitHub.Models;
using QMM.Tests.Unit.ModUpdates.WhenCheckingForUpdates;

namespace QMM.Tests.Unit.ModUpdates.WhenHittingTheRateLimit;

public class ForUpdateCheck : CheckerTestBase
{
    private static readonly DateTimeOffset ResetAt = new(2026, 11, 30, 14, 5, 0, TimeSpan.Zero);

    [Test]
    public async Task WhenTheUserWaits_TheRepositoryIsAskedAgain_AndTheOthersAreChecked()
    {
        RateLimitedThenRelease("First", ResetAt, "v2", Baseline.AddDays(2));
        Release("Second", "v2", Baseline.AddDays(2));
        RateLimitPrompt.WaitForResetAsync(ResetAt, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Checker.CheckAsync([GitHubMod("First", "First"), GitHubMod("Second", "Second")], askOnRateLimit: true);

        await Assert.That(result.Errors).IsEmpty();
        await Assert.That(result.Updates.Select(update => update.Mod.Folder)).IsEquivalentTo(["First", "Second"]);
        await GitHub.Received(2).GetReleaseAsync("owner", "First", null, false, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task WhenTheUserStops_ItIsAnError_AndGitHubIsNotAskedAgain()
    {
        ReleaseError("First", GitHubApiErrorKind.RateLimited, "GitHub rate limit reached, try again after 14:05.", ResetAt);
        Release("Second", "v2", Baseline.AddDays(2));
        RateLimitPrompt.WaitForResetAsync(ResetAt, Arg.Any<CancellationToken>()).Returns(false);

        var result = await Checker.CheckAsync([GitHubMod("First", "First"), GitHubMod("Second", "Second")], askOnRateLimit: true);

        await Assert.That(result.Errors).IsEquivalentTo(["owner/First: GitHub rate limit reached, try again after 14:05."]);
        await GitHub.Received(1).GetReleaseAsync("owner", "First", null, false, Arg.Any<CancellationToken>());
        await GitHub.DidNotReceive().GetReleaseAsync("owner", "Second", null, false, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task TheQuietCheck_DoesNotAsk()
    {
        ReleaseError("First", GitHubApiErrorKind.RateLimited, "GitHub rate limit reached.", ResetAt);

        var result = await Checker.CheckAsync([GitHubMod("First", "First")]);

        await Assert.That(result.Errors.Count).IsEqualTo(1);
        await RateLimitPrompt.DidNotReceiveWithAnyArgs().WaitForResetAsync(default, default);
    }

    [Test]
    public async Task WithoutAResetTime_ItDoesNotAsk()
    {
        ReleaseError("First", GitHubApiErrorKind.RateLimited, "GitHub rate limit reached.");

        var result = await Checker.CheckAsync([GitHubMod("First", "First")], askOnRateLimit: true);

        await Assert.That(result.Errors.Count).IsEqualTo(1);
        await RateLimitPrompt.DidNotReceiveWithAnyArgs().WaitForResetAsync(default, default);
    }

    [Test]
    public async Task WhenTheLimitIsStillUsedUpAfterTheWait_ItAsksAgain()
    {
        ReleaseError("First", GitHubApiErrorKind.RateLimited, "GitHub rate limit reached.", ResetAt);
        RateLimitPrompt.WaitForResetAsync(ResetAt, Arg.Any<CancellationToken>()).Returns(true, false);

        var result = await Checker.CheckAsync([GitHubMod("First", "First")], askOnRateLimit: true);

        await Assert.That(result.Errors.Count).IsEqualTo(1);
        await RateLimitPrompt.Received(2).WaitForResetAsync(ResetAt, Arg.Any<CancellationToken>());
    }
}