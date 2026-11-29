using Avalonia.Controls;

namespace QMM.App.Dialogs.Abstractions;

/// <summary>
/// Creates the registered view for a view model.
/// </summary>
public interface IViewFactory
{
    /// <summary>
    /// Creates the view registered for <paramref name="viewModel" />'s type, with the view model as its data context.
    /// </summary>
    /// <exception cref="InvalidOperationException">No view is registered for the view model's type.</exception>
    Control Create(object viewModel);
}