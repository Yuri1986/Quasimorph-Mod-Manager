using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;
using QMM.Core.ModUpdates.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Turns a mod's state into the text the library rows and the details panel show: its status, its problems (the row's
/// warnings), its load failure and its Workshop ban.
/// </summary>
public interface IModStateFormatter
{
    /// <summary>
    /// The status as the library shows it, for example "Up to date" or "Unknown baseline".
    /// </summary>
    string FormatStatus(ModStatus status);

    /// <summary>
    /// The details panel's Status: the update status, after the installed release's tag for a GitHub mod ("v1.5.5 · Pinned"),
    /// with the newer release's tag when <paramref name="remote" /> found one ("v1.5.5 · Update available: v1.6.0").
    /// </summary>
    /// <param name="mod">The mod.</param>
    /// <param name="status">Its status.</param>
    /// <param name="remote">What the last update check found for it, or <see langword="null" />.</param>
    string FormatDetailsStatus(InstalledMod mod, ModStatus status, RemoteModVersion? remote);

    /// <summary>
    /// One sentence that describes <paramref name="problem" />.
    /// </summary>
    string FormatProblem(ModProblem problem);

    /// <summary>
    /// The text shown next to a mod that failed to load: the log's time (local) and the reason.
    /// </summary>
    string FormatLoadFailure(ModLoadFailure failure, DateTimeOffset loggedAt);

    /// <summary>
    /// The warning shown on a Workshop mod that Steam banned, with Steam's reason when it sent one.
    /// </summary>
    string FormatBan(string? banReason);
}