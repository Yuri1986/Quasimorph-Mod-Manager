using Avalonia.Controls;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;

namespace QMM.App.Dialogs.Services;

/// <summary>
/// <see cref="IViewFactory" /> over the <see cref="ViewRegistration" />s added with <c>AddQmmView</c>.
/// </summary>
public sealed class ViewFactory(IEnumerable<ViewRegistration> registrations) : IViewFactory
{
    /// <inheritdoc />
    public Control Create(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        var type = viewModel.GetType();
        var registration = registrations.LastOrDefault(r => r.ViewModelType == type)
            ?? throw new InvalidOperationException($"No view is registered for {type.FullName}.");

        var view = registration.CreateView();
        view.DataContext = viewModel;
        return view;
    }
}