using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

using QMM.App.Dialogs.Abstractions;

namespace QMM.App.Dialogs.Services;

/// <summary>
/// <see cref="IWindowOwnerProvider" /> over the desktop lifetime's open windows.
/// </summary>
public sealed class DesktopWindowOwnerProvider : IWindowOwnerProvider
{
    private readonly IClassicDesktopStyleApplicationLifetime _lifetime;

    public DesktopWindowOwnerProvider(IClassicDesktopStyleApplicationLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(lifetime);
        _lifetime = lifetime;
    }

    /// <inheritdoc />
    public Window? GetOwner() => _lifetime.Windows.FirstOrDefault(w => w.IsActive) ?? _lifetime.MainWindow;
}