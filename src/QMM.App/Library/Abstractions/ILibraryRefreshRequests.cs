namespace QMM.App.Library.Abstractions;

/// <summary>
/// Lets work that changed the mods folder (an update, a sync) ask the library to scan again, without depending on the
/// library view model. Thread-safe.
/// </summary>
public interface ILibraryRefreshRequests
{
    /// <summary>
    /// Raised by <see cref="Request" />, on the calling thread.
    /// </summary>
    event EventHandler? Requested;

    /// <summary>
    /// Asks the library to scan again. The caller has already passed the operation guard for its own work.
    /// </summary>
    void Request();
}