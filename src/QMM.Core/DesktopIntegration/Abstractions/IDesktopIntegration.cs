using QMM.Core.DesktopIntegration.Models;

namespace QMM.Core.DesktopIntegration.Abstractions;

/// <summary>
/// The application-menu entry and the desktop shortcut that QMM itself manages (ADR 0014). On Linux the AppImage and
/// the tar.gz have no installer, so QMM offers them; on Windows the installer owns the shortcuts and nothing is
/// available here.
/// </summary>
public interface IDesktopIntegration
{
    /// <summary>
    /// Whether QMM manages the entries on this system. When <see langword="false" />, <see cref="GetStateAsync" /> reports
    /// none and the other members do nothing.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Which of QMM's entries exist now. The files are read on the thread pool, never on the caller's thread.
    /// </summary>
    Task<DesktopIntegrationState> GetStateAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the entries <paramref name="wanted" /> asks for, pointing at the running copy, and deletes the others.
    /// </summary>
    /// <exception cref="IOException">An entry can't be written or deleted, or there is no desktop folder.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not write an entry's folder.</exception>
    Task ApplyAsync(DesktopIntegrationState wanted, CancellationToken cancellationToken = default);

    /// <summary>
    /// Points the existing entries at the running copy again when it moved. Never throws; problems are logged.
    /// </summary>
    Task RefreshAsync(CancellationToken cancellationToken = default);
}