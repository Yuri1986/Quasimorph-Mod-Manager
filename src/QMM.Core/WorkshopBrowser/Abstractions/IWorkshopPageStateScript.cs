using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Core.WorkshopBrowser.Abstractions;

/// <summary>
/// Builds the script that hands the installed and queued IDs to the page script (<c>window.qmmSetState</c>).
/// </summary>
public interface IWorkshopPageStateScript
{
    /// <summary>
    /// Builds a script that calls <c>window.qmmSetState({installed, queued})</c> with the IDs as strings, and does
    /// nothing when the page script isn't loaded.
    /// </summary>
    string Build(WorkshopPageState state);
}