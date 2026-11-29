using QMM.Core.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Turns library data into the text the library list and the Problems panel show.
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
}