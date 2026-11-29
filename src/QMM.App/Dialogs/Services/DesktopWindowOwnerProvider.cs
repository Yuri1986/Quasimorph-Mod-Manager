using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

using QMM.App.Dialogs.Abstractions;

namespace QMM.App.Dialogs.Services;

/// <summary>
/// <see cref="IWindowOwnerProvider" /> over the desktop lifetime's open windows.
/// </summary>
public sealed class DesktopWindowOwnerProvider(IClassicDesktopStyleApplicationLifetime lifetime) : IWindowOwnerProvider
{
    /// <inheritdoc />
    public Window? GetOwner() => lifetime.Windows.FirstOrDefault(w => w.IsActive) ?? lifetime.MainWindow;
}