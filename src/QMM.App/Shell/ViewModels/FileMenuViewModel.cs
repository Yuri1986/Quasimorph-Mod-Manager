using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Lifetime.Abstractions;
using QMM.App.Settings.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The File menu's commands. The first-run wizard is reopened from the Settings window, not from this menu.
/// </summary>
public sealed partial class FileMenuViewModel(
    IApplicationLifetimeService lifetime,
    ISettingsWindowOpener settingsWindow)
{
    /// <summary>
    /// File → Settings.
    /// </summary>
    public ICommand OpenSettingsCommand { get; } = new AsyncRelayCommand(settingsWindow.OpenAsync);

    [RelayCommand]
    private void Exit() => lifetime.Shutdown();
}