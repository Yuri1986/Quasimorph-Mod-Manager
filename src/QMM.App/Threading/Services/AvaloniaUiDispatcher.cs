using Avalonia.Threading;

using QMM.App.Threading.Abstractions;

namespace QMM.App.Threading.Services;

/// <summary>
/// <see cref="IUiDispatcher" /> on Avalonia's UI thread dispatcher.
/// </summary>
public sealed class AvaloniaUiDispatcher : IUiDispatcher
{
    /// <inheritdoc />
    public void Post(Action action) => Dispatcher.UIThread.Post(action);
}