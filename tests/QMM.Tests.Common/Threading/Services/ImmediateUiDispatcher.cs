using QMM.App.Threading.Abstractions;

namespace QMM.Tests.Common.Threading.Services;

/// <summary>
/// <see cref="IUiDispatcher" /> that runs the work at once on the calling thread, for view model tests.
/// </summary>
public sealed class ImmediateUiDispatcher : IUiDispatcher
{
    /// <inheritdoc />
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        action();
    }
}