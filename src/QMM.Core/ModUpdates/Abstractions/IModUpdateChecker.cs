using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Abstractions;

/// <summary>
/// Finds outdated mods (spec "Mod updates"): one batched <c>GetPublishedFileDetails</c> call for every Workshop mod with
/// a known baseline, and one release request per GitHub repository (answered from the <c>ETag</c> cache when nothing
/// changed). Pinned GitHub mods, Workshop mods with an unknown baseline, and archive and manual mods aren't checked.
/// </summary>
public interface IModUpdateChecker
{
    /// <summary>
    /// Checks <paramref name="mods" />. A source that can't be asked (Steam offline, a GitHub rate limit) is reported
    /// in <see cref="ModUpdateCheckResult.Errors" />; the other sources are still checked.
    /// </summary>
    /// <param name="mods">The installed mods.</param>
    /// <param name="askOnRateLimit">When GitHub's rate limit runs out and GitHub said when it resets: ask through
    /// <c>IGitHubRateLimitPrompt</c> whether to wait for the reset and go on, instead of stopping the GitHub checks.
    /// The menu commands ask; the quiet startup check doesn't.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<ModUpdateCheckResult> CheckAsync(
        IReadOnlyList<InstalledMod> mods,
        bool askOnRateLimit = false,
        CancellationToken cancellationToken = default);
}