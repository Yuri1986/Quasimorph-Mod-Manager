using QMM.Core.Library.Models;
using QMM.Core.LoadFailures.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Turns library data into the text the library list, the Problems panel and the dialogs about mods show.
/// </summary>
public interface IModDisplayFormatter
{
    /// <summary>
    /// The mod's title: the one recorded in QMM state, else the folder name without a leading Workshop ID, else the
    /// folder name.
    /// </summary>
    string FormatTitle(InstalledMod mod);

    /// <summary>
    /// The source with its ID, for example "Workshop 3348894966", "GitHub owner/repo", "Archive mod.zip" or "Manual".
    /// </summary>
    string FormatSource(ModSource source);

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
    /// <paramref name="time" /> in the local time zone as <c>yyyy-MM-dd HH:mm</c>.
    /// </summary>
    string FormatLocalTime(DateTimeOffset time);

    /// <summary>
    /// The warning shown on a Workshop mod that Steam banned, with Steam's reason when it sent one.
    /// </summary>
    string FormatBan(string? banReason);
}