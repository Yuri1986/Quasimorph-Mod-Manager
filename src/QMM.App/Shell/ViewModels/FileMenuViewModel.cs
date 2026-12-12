using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Lifetime.Abstractions;
using QMM.App.Settings.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The File menu's commands. The first-run wizard is reopened from the Settings window, not from this menu.
/// </summary>
public sealed partial class FileMenuViewModel
{
    private readonly IApplicationLifetimeService _lifetime;

    public FileMenuViewModel(
        IApplicationLifetimeService lifetime,
        ISettingsWindowOpener settingsWindow)
    {
        ArgumentNullException.ThrowIfNull(lifetime);
        ArgumentNullException.ThrowIfNull(settingsWindow);
        _lifetime = lifetime;
        OpenSettingsCommand = new AsyncRelayCommand(settingsWindow.OpenAsync);
    }

    /// <summary>
    /// File → Settings.
    /// </summary>
    public ICommand OpenSettingsCommand { get; }

    [RelayCommand]
    private void Exit() => _lifetime.Shutdown();
}