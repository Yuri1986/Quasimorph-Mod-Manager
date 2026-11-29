namespace QMM.Core.Operations.Abstractions;

/// <summary>
/// Tracks the operations that are running, so work that must not overlap them (such as QMM's self-update) can wait
/// or refuse. Thread-safe.
/// </summary>
public interface IOperationTracker
{
    /// <summary>
    /// Raised after an operation starts or ends, on the thread that started or ended it.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// Whether any operation is running.
    /// </summary>
    bool IsBusy { get; }

    /// <summary>
    /// The names of the running operations, oldest first.
    /// </summary>
    IReadOnlyList<string> Running { get; }

    /// <summary>
    /// Marks <paramref name="name" /> as running until the returned handle is disposed. Disposing it twice ends the
    /// operation once.
    /// </summary>
    /// <param name="name">What the user sees, for example "Installing 3 mods".</param>
    IDisposable Begin(string name);
}