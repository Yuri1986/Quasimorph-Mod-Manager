namespace QMM.Core.ModUpdates.Models;

/// <summary>
/// What one update check found.
/// </summary>
/// <param name="Updates">The outdated mods, in the order they were given.</param>
/// <param name="Versions">The newest version of each checked mod's source, by folder name (compared by
/// <see cref="QMM.Core.AppData.Abstractions.IAppDataLocation.PathComparison" />). Mods
/// whose source couldn't be asked are missing.</param>
/// <param name="Errors">Why a source couldn't be asked (Steam or a GitHub repository), one sentence each; empty when
/// every request worked.</param>
/// <param name="Checked">The folders whose source answered (compared like <paramref name="Versions" />). One without an entry in
/// <paramref name="Versions" /> has nothing to show (for example a Workshop mod with an unknown baseline that isn't
/// banned).</param>
public sealed record ModUpdateCheckResult(
    IReadOnlyList<ModUpdateCandidate> Updates,
    IReadOnlyDictionary<string, RemoteModVersion> Versions,
    IReadOnlyList<string> Errors,
    IReadOnlySet<string> Checked)
{
    /// <summary>
    /// The result of a check with nothing to check. Its collections are empty, so how they compare keys doesn't matter.
    /// </summary>
    public static readonly ModUpdateCheckResult Empty = new([], new Dictionary<string, RemoteModVersion>(), [], new HashSet<string>());
}