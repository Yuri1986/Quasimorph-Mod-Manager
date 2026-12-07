using QMM.App.Library.ViewModels;
using QMM.Core.LoadFailures.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Reads the load failures of the last game start from <c>Player.log</c>: quietly during a scan, and with the Player.log
/// check dialog for "Check Player.log". Errors are shown, not thrown.
/// </summary>
public interface IPlayerLogCheckWorkflow
{
    /// <summary>
    /// For a scan: reads Player.log when the load-failure panel's settings are valid. Shows no dialog.
    /// </summary>
    /// <returns>The report, or <see langword="null" /> when the settings are invalid, there is no Player.log, or it
    /// can't be read (logged).</returns>
    Task<PlayerLogReport?> ReadQuietlyAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// "Check Player.log": passes the load-failure panel's guard, reads Player.log (an unreadable file is reported),
    /// hands the report to <paramref name="show" /> (also when there is no Player.log), then says that there is none or
    /// shows the check dialog over <paramref name="rows" />.
    /// </summary>
    /// <returns>The folder of the mod the dialog's "Show mod" picked, or <see langword="null" />.</returns>
    Task<string?> CheckAsync(IReadOnlyList<ModRowViewModel> rows, Action<PlayerLogReport?> show);
}