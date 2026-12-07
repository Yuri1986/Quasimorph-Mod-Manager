using QMM.App.Operations.Abstractions;
using QMM.Core.Operations.Models;

namespace QMM.App.Operations.ViewModels;

/// <summary>
/// One <see cref="OperationMarkerViewModel" /> per <see cref="Operation" />, shared by every menu that shows it.
/// Register it as a singleton (shared state).
/// </summary>
public sealed class OperationMarkersViewModel : IOperationMarkerUpdates
{
    private readonly Dictionary<Operation, OperationMarkerViewModel> _markers =
        Enum.GetValues<Operation>().ToDictionary(operation => operation, operation => new OperationMarkerViewModel(operation));

    /// <summary>
    /// The marker of <paramref name="operation" />.
    /// </summary>
    public OperationMarkerViewModel this[Operation operation] => _markers[operation];

    /// <summary>
    /// Every marker, in <see cref="Operation" /> order.
    /// </summary>
    public IEnumerable<OperationMarkerViewModel> All => _markers.Values;

    /// <inheritdoc />
    public void UpdateAll(Func<Operation, IReadOnlyCollection<string>> reasonsFor)
    {
        ArgumentNullException.ThrowIfNull(reasonsFor);
        foreach (var marker in _markers.Values)
        {
            marker.Update(reasonsFor(marker.Operation));
        }
    }
}