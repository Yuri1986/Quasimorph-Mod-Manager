using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Lifetime.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// View model for the main window. Only Exit is wired in the scaffold.
/// </summary>
public sealed partial class MainWindowViewModel(IApplicationLifetimeService lifetime) : ObservableObject
{
    /// <summary>
    /// The window title.
    /// </summary>
    public string Title { get; } = Core.ProductInfo.DisplayName;

    [RelayCommand]
    private void Exit() => lifetime.Shutdown();
}