using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

using QMM.App.Dialogs.Abstractions;

namespace QMM.App.Dialogs.Services;

/// <summary>
/// <see cref="IWindowService" /> that shows each view model's registered window, owned by the main window.
/// </summary>
public sealed class AvaloniaWindowService(IViewFactory views, IClassicDesktopStyleApplicationLifetime lifetime)
    : IWindowService
{
    /// <inheritdoc />
    public void Show(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        var open = lifetime.Windows.FirstOrDefault(w => ReferenceEquals(w.DataContext, viewModel));
        if (open is not null)
        {
            open.Activate();
            return;
        }

        if (views.Create(viewModel) is not Window window)
        {
            throw new InvalidOperationException(
                $"The view registered for {viewModel.GetType().FullName} must be a Window to open it as a window.");
        }

        if (lifetime.MainWindow is { IsVisible: true } owner)
        {
            window.Show(owner);
        }
        else
        {
            window.Show();
        }
    }
}