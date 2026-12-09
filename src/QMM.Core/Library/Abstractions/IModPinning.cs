using QMM.Core.Library.Models;

namespace QMM.Core.Library.Abstractions;

/// <summary>
/// Pins a GitHub mod to the release it has installed, or a Workshop mod to the copy it has installed, or unpins either
/// so updates are offered again (spec "From GitHub" and "Mod updates"). The choice is stored with the mod's source in
/// <c>state.json</c>.
/// </summary>
public interface IModPinning
{
    /// <summary>
    /// Pins the GitHub or Workshop mod in <paramref name="folder" /> to what it has installed.
    /// </summary>
    /// <param name="folder">The mod's folder name under the mods folder.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>The source as now stored, or <see langword="null" /> when <c>state.json</c> records no GitHub or
    /// Workshop mod in that folder (nothing was changed).</returns>
    Task<ModSource?> PinAsync(string folder, CancellationToken cancellationToken = default);

    /// <summary>
    /// Unpins the GitHub or Workshop mod in <paramref name="folder" />, so update checks offer newer versions.
    /// </summary>
    /// <param name="folder">The mod's folder name under the mods folder.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>The source as now stored, or <see langword="null" /> when <c>state.json</c> records no GitHub or
    /// Workshop mod in that folder (nothing was changed).</returns>
    Task<ModSource?> UnpinAsync(string folder, CancellationToken cancellationToken = default);
}