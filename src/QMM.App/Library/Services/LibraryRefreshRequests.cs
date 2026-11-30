using QMM.App.Library.Abstractions;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="ILibraryRefreshRequests" /> as a plain event. Register it as a singleton, so requesters and the library
/// share it.
/// </summary>
public sealed class LibraryRefreshRequests : ILibraryRefreshRequests
{
    /// <inheritdoc />
    public event EventHandler? Requested;

    /// <inheritdoc />
    public void Request() => Requested?.Invoke(this, EventArgs.Empty);
}