using QMM.Core.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Names a mod the way the library list and the dialogs about mods show it: its title and its source.
/// </summary>
public interface IModLabelFormatter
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
}