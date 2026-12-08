using QMM.Core.Library.Models;

namespace QMM.Core.GitHub.Abstractions;

/// <summary>
/// Pins a GitHub mod to the release it has installed, or unpins it so update checks follow new releases again (spec
/// "From GitHub"). The choice is stored with the mod's source in <c>state.json</c>.
/// </summary>
public interface IGitHubModPinning
{
    /// <summary>
    /// Pins the GitHub mod in <paramref name="folder" /> to its installed release.
    /// </summary>
    /// <param name="folder">The mod's folder name under the mods folder.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>The source as now stored, or <see langword="null" /> when <c>state.json</c> records no GitHub mod in
    /// that folder (nothing was changed).</returns>
    Task<GitHubModSource?> PinAsync(string folder, CancellationToken cancellationToken = default);

    /// <summary>
    /// Unpins the GitHub mod in <paramref name="folder" />, so update checks offer newer releases.
    /// </summary>
    /// <param name="folder">The mod's folder name under the mods folder.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>The source as now stored, or <see langword="null" /> when <c>state.json</c> records no GitHub mod in
    /// that folder (nothing was changed).</returns>
    Task<GitHubModSource?> UnpinAsync(string folder, CancellationToken cancellationToken = default);
}