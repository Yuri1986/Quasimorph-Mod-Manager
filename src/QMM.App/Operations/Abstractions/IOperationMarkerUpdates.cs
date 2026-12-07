using QMM.Core.Operations.Models;

namespace QMM.App.Operations.Abstractions;

/// <summary>
/// The warning markers of the operations' menu items, as the setup status monitor sets them.
/// </summary>
public interface IOperationMarkerUpdates
{
    /// <summary>
    /// Sets the marker of every operation: <paramref name="reasonsFor" /> returns the reasons it can't start (empty
    /// hides its marker). Call it on the UI thread.
    /// </summary>
    void UpdateAll(Func<Operation, IReadOnlyCollection<string>> reasonsFor);
}