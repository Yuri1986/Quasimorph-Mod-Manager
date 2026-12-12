using QMM.Core.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// The authors' names the Inactive list sorts by (issue #177), by mod folder: looked up together and kept for the run.
/// A mod whose lookup failed keeps the name the details panel shows meanwhile and is asked again with the next lookup
/// (when mods not asked yet come along, or after <see cref="ForgetFailures" />), not at once. Its state belongs to the
/// one sort menu that takes it. Use it on the UI thread.
/// </summary>
public interface IModAuthorSortNames
{
    /// <summary>
    /// The known authors' names by mod folder; a folder it lacks has no known author.
    /// </summary>
    IReadOnlyDictionary<string, string> Names { get; }

    /// <summary>
    /// The mods of <paramref name="mods" /> to look up now: those not answered yet, unless each of them failed before
    /// (then none). When there are any, the mods that failed before are asked again with them, so they no longer count
    /// as failed.
    /// </summary>
    IReadOnlyList<InstalledMod> TakeLookups(IEnumerable<InstalledMod> mods);

    /// <summary>
    /// Looks up the authors of <paramref name="mods" /> together and keeps their names; a mod that wasn't answered (also
    /// when the lookup fails as a whole) counts as failed.
    /// </summary>
    Task LookUpAsync(IReadOnlyList<InstalledMod> mods);

    /// <summary>
    /// Counts no mod as failed any more, so the next lookup asks them again (the order was chosen again).
    /// </summary>
    void ForgetFailures();
}