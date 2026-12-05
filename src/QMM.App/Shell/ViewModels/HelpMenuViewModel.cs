using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Help.ViewModels;
using QMM.App.SelfUpdate.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Versioning.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The Help menu's commands.
/// </summary>
public sealed class HelpMenuViewModel
{
    private readonly IDialogService _dialogs;
    private readonly IVersionProvider _version;
    private readonly IShellLauncher _shell;

    /// <summary>
    /// Creates the menu's commands.
    /// </summary>
    public HelpMenuViewModel(
        LogPaneViewModel logPane,
        IDialogService dialogs,
        IVersionProvider version,
        IShellLauncher shell,
        ISelfUpdateWorkflow selfUpdate)
    {
        ArgumentNullException.ThrowIfNull(selfUpdate);
        ArgumentNullException.ThrowIfNull(logPane);
        _dialogs = dialogs;
        _version = version;
        _shell = shell;
        OpenLogFolderCommand = logPane.OpenLogFolderCommand;
        AboutCommand = new AsyncRelayCommand(ShowAboutAsync);
        CheckForQmmUpdatesCommand = new AsyncRelayCommand(() => selfUpdate.CheckAsync());
    }

    /// <summary>
    /// Help → Check for QMM updates: the check and prompt, or "You're on the latest version".
    /// </summary>
    public ICommand CheckForQmmUpdatesCommand { get; }

    /// <summary>
    /// Help → Open log folder: the folder this run logs to (the log drawer's command).
    /// </summary>
    public ICommand OpenLogFolderCommand { get; }

    /// <summary>
    /// Help → About.
    /// </summary>
    public ICommand AboutCommand { get; }

    private Task<bool> ShowAboutAsync() =>
        _dialogs.ShowDialogAsync(new AboutViewModel(_version.InformationalVersion, _shell));
}