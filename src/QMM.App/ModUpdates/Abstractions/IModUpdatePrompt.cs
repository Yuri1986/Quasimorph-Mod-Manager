using QMM.Core.ModUpdates.Models;

namespace QMM.App.ModUpdates.Abstractions;

/// <summary>
/// Shows the update dialog (spec "Mod updates", Startup dialog): every outdated mod with a checkbox, ticked by default.
/// </summary>
public interface IModUpdatePrompt
{
    /// <summary>
    /// Asks which of <paramref name="updates" /> to update.
    /// </summary>
    /// <returns>The chosen mods ("Update selected" or "Update all"); empty for "Not now" or a closed dialog.</returns>
    Task<IReadOnlyList<ModUpdateCandidate>> ChooseAsync(IReadOnlyList<ModUpdateCandidate> updates);
}