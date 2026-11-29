using Avalonia.Controls;
using Avalonia.Threading;

using QMM.App.Lifetime.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// Shuts the app down once the main window has opened. Used by the smoke tests (<c>--exit-after-startup</c>).
/// </summary>
public sealed class ExitAfterStartupBehavior(IApplicationLifetimeService lifetime)
{
    /// <summary>
    /// Shuts down after <paramref name="window" /> has opened and rendered its first frame.
    /// </summary>
    public void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.Opened += (_, _) => Dispatcher.UIThread.Post(() => lifetime.Shutdown(), DispatcherPriority.Background);
    }
}