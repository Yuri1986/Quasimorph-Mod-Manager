using QMM.App.Library.Models;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Creates the scan coordinator of a library.
/// </summary>
public interface ILibraryScanCoordinatorFactory
{
    /// <summary>
    /// Creates the scan coordinator that hands each scan's result to <paramref name="show" />, on the UI thread. The
    /// caller owns (and disposes) it.
    /// </summary>
    ILibraryScanCoordinator Create(Action<LibraryScanResult> show);
}