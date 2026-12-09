using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Abstractions;

/// <summary>
/// Finds outdated mods (spec "Mod updates"): one batched <c>GetPublishedFileDetails</c> call for every Workshop mod with
/// a known baseline, and one release request per GitHub repository (answered from the <c>ETag</c> cache when nothing
/// changed). Pinned GitHub mods, Workshop mods with an unknown baseline, and archive and manual mods aren't checked.
/// A pinned Workshop mod is still read (its ban and newer version show in the library) but never listed as an update.
/// </summary>
public interface IModUpdateChecker
{
    /// <summary>
    /// Checks <paramref name="mods" />. A source that can't be asked (Steam offline, a GitHub rate limit) is reported
    /// in <see cref="ModUpdateCheckResult.Errors" />; the other sources are still checked.
    /// </summary>
    /// <param name="mods">The installed mods.</param>
    /// <remarks>When GitHub's rate limit runs out and GitHub said when it resets, <c>IGitHubRateLimitPrompt</c> asks
    /// whether to wait for the reset and go on, or stop the GitHub checks.</remarks>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken" /> was cancelled.</exception>
    Task<ModUpdateCheckResult> CheckAsync(
        IReadOnlyList<InstalledMod> mods,
        CancellationToken cancellationToken = default);
}