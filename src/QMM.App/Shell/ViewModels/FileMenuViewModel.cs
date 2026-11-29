using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Lifetime.Abstractions;
using QMM.App.Shell.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The File menu's commands.
/// </summary>
public sealed partial class FileMenuViewModel(IApplicationLifetimeService lifetime)
{
    /// <summary>
    /// File → Settings.
    /// </summary>
    public ICommand OpenSettingsCommand { get; } = new UnavailableCommand("F08");

    /// <summary>
    /// File → Run first-run wizard.
    /// </summary>
    public ICommand RunFirstRunWizardCommand { get; } = new UnavailableCommand("F08");

    [RelayCommand]
    private void Exit() => lifetime.Shutdown();
}