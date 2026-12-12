using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Abstractions;
using QMM.Core.WorkshopApi.Models;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenCheckingForUpdates;

/// <summary>
/// The real checker with the real Workshop and GitHub checkers, over a scripted Steam API and GitHub release client.
/// </summary>
public abstract class CheckerTestBase
{
    protected static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    protected CheckerTestBase()
    {
        Checker = new ModUpdateChecker(
            [
                new WorkshopUpdateChecker(Workshop, new WorkshopAddresses(), NullLogger<WorkshopUpdateChecker>.Instance),
                new GitHubUpdateChecker(GitHub, RateLimitPrompt, NullLogger<GitHubUpdateChecker>.Instance),
            ],
            new ModVersionComparer(),
            Location,
            NullLogger<ModUpdateChecker>.Instance);
        Workshop.GetDetailsAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<CancellationToken>()).Returns(call =>
            ApiError is { } error
                ? new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(error)
                : new WorkshopApiResult<IReadOnlyList<WorkshopItemLookup>>(
                    [.. call.Arg<IEnumerable<ulong>>().Select(id => Items.TryGetValue(id, out var updated)
                        ? new WorkshopItemLookup(
                            id,
                            Banned.ContainsKey(id) ? WorkshopItemStatus.Banned : WorkshopItemStatus.Ok,
                            new WorkshopItemDetails(id, $"Item {id}", updated),
                            Banned.GetValueOrDefault(id))
                        : new WorkshopItemLookup(id, WorkshopItemStatus.Unavailable, null))]));
    }

    protected LibraryFixture Fixture { get; } = new();

    /// <summary>
    /// Compares folder names ordinally, as on Linux.
    /// </summary>
    protected FixedAppDataLocation Location { get; } = new(Path.GetTempPath()) { PathComparison = StringComparison.Ordinal };

    protected IWorkshopApiClient Workshop { get; } = Substitute.For<IWorkshopApiClient>();

    protected IGitHubReleaseClient GitHub { get; } = Substitute.For<IGitHubReleaseClient>();

    protected IGitHubRateLimitPrompt RateLimitPrompt { get; } = Substitute.For<IGitHubRateLimitPrompt>();

    protected ModUpdateChecker Checker { get; }

    /// <summary>
    /// The Workshop items Steam knows, with their <c>time_updated</c>.
    /// </summary>
    protected Dictionary<ulong, DateTimeOffset> Items { get; } = [];

    /// <summary>
    /// The items of <see cref="Items" /> Steam banned, with the ban reason.
    /// </summary>
    protected Dictionary<ulong, string> Banned { get; } = [];

    /// <summary>
    /// Set to make the details call fail.
    /// </summary>
    protected WorkshopApiError? ApiError { get; set; }

    protected InstalledMod WorkshopMod(ulong id, DateTimeOffset? baseline, string title = "", bool pinned = false)
    {
        var folder = $"{id} Mod";
        var source = new WorkshopModSource(id, pinned);
        return Fixture.Mod(folder, $"Mod{id}", source, state: new ModStateEntry(folder, title, $"Mod{id}", source, baseline, FakeClock.DefaultStart));
    }

    protected InstalledMod GitHubMod(string folder, string repo, string tag = "v1.0", bool pinned = false)
    {
        var source = new GitHubModSource("owner", repo, "*.zip", tag, Baseline, false, pinned);
        return Fixture.Mod(folder, folder, source, state: new ModStateEntry(folder, folder, folder, source, null, FakeClock.DefaultStart));
    }

    protected void Release(string repo, string tag, DateTimeOffset publishedAt) =>
        GitHub.GetReleaseAsync("owner", repo, null, GitHubReleaseChannel.Stable, Arg.Any<CancellationToken>()).Returns(GitHubReleaseLookup.Found(
            new GitHubRelease(tag, tag, false, false, publishedAt, new Uri($"https://github.com/owner/{repo}/releases/tag/{tag}"), null, [])));

    protected void ReleaseError(string repo, GitHubApiErrorKind kind, string message, DateTimeOffset? resetAt = null) =>
        GitHub.GetReleaseAsync("owner", repo, null, GitHubReleaseChannel.Stable, Arg.Any<CancellationToken>())
            .Returns(GitHubReleaseLookup.Failed(new GitHubApiError(kind, message, resetAt)));

    /// <summary>
    /// The first request for <paramref name="repo" /> hits the rate limit (resetting at <paramref name="resetAt" />);
    /// the next one finds <paramref name="tag" />.
    /// </summary>
    protected void RateLimitedThenRelease(string repo, DateTimeOffset resetAt, string tag, DateTimeOffset publishedAt) =>
        GitHub.GetReleaseAsync("owner", repo, null, GitHubReleaseChannel.Stable, Arg.Any<CancellationToken>()).Returns(
            GitHubReleaseLookup.Failed(new GitHubApiError(GitHubApiErrorKind.RateLimited, "GitHub rate limit reached.", resetAt)),
            GitHubReleaseLookup.Found(new GitHubRelease(
                tag, tag, false, false, publishedAt, new Uri($"https://github.com/owner/{repo}/releases/tag/{tag}"), null, [])));
}