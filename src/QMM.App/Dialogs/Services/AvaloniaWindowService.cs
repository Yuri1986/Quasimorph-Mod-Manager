using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

using QMM.App.Dialogs.Abstractions;

namespace QMM.App.Dialogs.Services;

/// <summary>
/// <see cref="IWindowService" /> that shows each view model's registered window, owned by the main window.
/// </summary>
public sealed class AvaloniaWindowService : IWindowService
{
    private readonly IViewFactory _views;
    private readonly IClassicDesktopStyleApplicationLifetime _lifetime;

    public AvaloniaWindowService(IViewFactory views, IClassicDesktopStyleApplicationLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(lifetime);
        _views = views;
        _lifetime = lifetime;
    }

    /// <inheritdoc />
    public void Show(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        var open = _lifetime.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, viewModel));
        if (open is not null)
        {
            open.Activate();
            return;
        }

        if (_views.Create(viewModel) is not Window window)
        {
            throw new InvalidOperationException(
                $"The view registered for {viewModel.GetType().FullName} must be a Window to open it as a window.");
        }

        if (_lifetime.MainWindow is { IsVisible: true } owner)
        {
            window.Show(owner);
        }
        else
        {
            window.Show();
        }
    }
}