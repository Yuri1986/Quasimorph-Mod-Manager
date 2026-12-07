using Avalonia.Controls;

using QMM.App.Lifetime.Abstractions;
using QMM.App.Threading.Abstractions;

namespace QMM.App.Startup.Services;

/// <summary>
/// Shuts the app down once the main window has opened. Used by the smoke tests (<c>--exit-after-startup</c>).
/// </summary>
public sealed class ExitAfterStartupBehavior
{
    private readonly IApplicationLifetimeService _lifetime;
    private readonly IUiDispatcher _dispatcher;

    public ExitAfterStartupBehavior(IApplicationLifetimeService lifetime, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(lifetime);
        ArgumentNullException.ThrowIfNull(dispatcher);
        _lifetime = lifetime;
        _dispatcher = dispatcher;
    }

    /// <summary>
    /// Shuts down after <paramref name="window" /> has opened and rendered its first frame.
    /// </summary>
    public void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.Opened += (_, _) => _dispatcher.PostBackground(() => _lifetime.Shutdown());
    }
}