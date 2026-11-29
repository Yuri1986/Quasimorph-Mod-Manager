using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Lifetime.Abstractions;
using QMM.App.Settings.Abstractions;
using QMM.App.Setup.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The File menu's commands.
/// </summary>
public sealed partial class FileMenuViewModel(
    IApplicationLifetimeService lifetime,
    ISettingsWindowOpener settingsWindow,
    IFirstRunWizardOpener wizard)
{
    /// <summary>
    /// File → Settings.
    /// </summary>
    public ICommand OpenSettingsCommand { get; } = new AsyncRelayCommand(settingsWindow.OpenAsync);

    /// <summary>
    /// File → Run first-run wizard.
    /// </summary>
    public ICommand RunFirstRunWizardCommand { get; } = new AsyncRelayCommand(wizard.OpenAsync);

    [RelayCommand]
    private void Exit() => lifetime.Shutdown();
}