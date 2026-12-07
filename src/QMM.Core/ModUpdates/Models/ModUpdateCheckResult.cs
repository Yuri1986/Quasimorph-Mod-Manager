namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// What one update check found.
/// </summary>
/// <param name="Updates">The outdated mods, in the order they were given.</param>
/// <param name="Versions">The newest version of each checked mod's source, by folder name (case-insensitive). Mods
/// whose source couldn't be asked are missing.</param>
/// <param name="Errors">Why a source couldn't be asked (Steam or a GitHub repository), one sentence each; empty when
/// every request worked.</param>
/// <param name="Checked">The folders whose source answered (case-insensitive). One without an entry in
/// <paramref name="Versions" /> has nothing to show (for example a Workshop mod with an unknown baseline that isn't
/// banned).</param>
public sealed record ModUpdateCheckResult(
    IReadOnlyList<ModUpdateCandidate> Updates,
    IReadOnlyDictionary<string, RemoteModVersion> Versions,
    IReadOnlyList<string> Errors,
    IReadOnlySet<string> Checked)
{
    /// <summary>
    /// The result of a check with nothing to check.
    /// </summary>
    public static readonly ModUpdateCheckResult Empty =
        new([], new Dictionary<string, RemoteModVersion>(StringComparer.OrdinalIgnoreCase), [], new HashSet<string>(StringComparer.OrdinalIgnoreCase));
}