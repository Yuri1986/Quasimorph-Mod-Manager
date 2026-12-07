using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Turns a mod's state into the text the library rows and the Problems panel show: its status, its problems, its load
/// failure and its Workshop ban.
/// </summary>
public interface IModStateFormatter
{
    /// <summary>
    /// The status as the library shows it, for example "Up to date" or "Unknown baseline".
    /// </summary>
    string FormatStatus(ModStatus status);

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
