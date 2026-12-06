using Avalonia.Controls.ApplicationLifetimes;

using QMM.App.Lifetime.Abstractions;

namespace QMM.App.Lifetime.Services;

/// <summary>
/// <see cref="IApplicationLifetimeService" /> on top of Avalonia's classic desktop lifetime.
/// </summary>
public sealed class DesktopApplicationLifetimeService : IApplicationLifetimeService
{
    private readonly IClassicDesktopStyleApplicationLifetime _lifetime;

    public DesktopApplicationLifetimeService(IClassicDesktopStyleApplicationLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(lifetime);
        _lifetime = lifetime;
    }

    /// <inheritdoc />
    public void Shutdown(int exitCode = 0) => _lifetime.Shutdown(exitCode);
}