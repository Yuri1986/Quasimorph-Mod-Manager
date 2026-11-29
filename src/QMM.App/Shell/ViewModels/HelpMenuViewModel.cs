using System.Windows.Input;

using QMM.App.Shell.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The Help menu's commands.
/// </summary>
public sealed class HelpMenuViewModel
{
    /// <summary>
    /// Help → Check for QMM updates.
    /// </summary>
    public ICommand CheckForQmmUpdatesCommand { get; } = new UnavailableCommand("F22");

    /// <summary>
    /// Help → Open log folder.
    /// </summary>
    public ICommand OpenLogFolderCommand { get; } = new UnavailableCommand("F08");

    /// <summary>
    /// Help → About.
    /// </summary>
    public ICommand AboutCommand { get; } = new UnavailableCommand("F08");
}