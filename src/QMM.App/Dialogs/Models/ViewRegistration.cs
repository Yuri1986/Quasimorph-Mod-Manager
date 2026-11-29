using Avalonia.Controls;

namespace QMM.App.Dialogs.Models;

/// <summary>
/// Maps a view model type to the factory of its view. Registered through <c>AddQmmView</c>.
/// </summary>
/// <param name="ViewModelType">The view model type.</param>
/// <param name="CreateView">Creates a new view (a control, or a window for secondary windows).</param>
public sealed record ViewRegistration(Type ViewModelType, Func<Control> CreateView);