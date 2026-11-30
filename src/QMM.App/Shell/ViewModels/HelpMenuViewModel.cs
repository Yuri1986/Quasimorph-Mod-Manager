using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Help.ViewModels;
using QMM.App.SelfUpdate.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Logging.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Versioning.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The Help menu's commands.
/// </summary>
public sealed class HelpMenuViewModel
{
    private readonly ILogSession _logSession;
    private readonly IFolderOpener _folders;
    private readonly IDialogService _dialogs;
    private readonly IVersionProvider _version;
    private readonly IShellLauncher _shell;

    /// <summary>
    /// Creates the menu's commands.
    /// </summary>
    public HelpMenuViewModel(
        ILogSession logSession,
        IFolderOpener folders,
        IDialogService dialogs,
        IVersionProvider version,
        IShellLauncher shell,
        ISelfUpdateWorkflow selfUpdate)
    {
        ArgumentNullException.ThrowIfNull(selfUpdate);
        _logSession = logSession;
        _folders = folders;
        _dialogs = dialogs;
        _version = version;
        _shell = shell;
        OpenLogFolderCommand = new AsyncRelayCommand(OpenLogFolderAsync);
        AboutCommand = new AsyncRelayCommand(ShowAboutAsync);
        CheckForQmmUpdatesCommand = new AsyncRelayCommand(() => selfUpdate.CheckAsync());
    }

    /// <summary>
    /// Help → Check for QMM updates: the check and prompt, or "You're on the latest version".
    /// </summary>
    public ICommand CheckForQmmUpdatesCommand { get; }

    /// <summary>
    /// Help → Open log folder: the folder this run logs to.
    /// </summary>
    public ICommand OpenLogFolderCommand { get; }

    /// <summary>
    /// Help → About.
    /// </summary>
    public ICommand AboutCommand { get; }

    private Task OpenLogFolderAsync()
    {
        var target = _logSession.Target;
        return target.Folder is { } folder
            ? _folders.OpenAsync(folder, "the log folder")
            : _dialogs.ShowMessageAsync(
                "Open log folder",
                $"This run doesn't write a log file. {target.Problem}".TrimEnd());
    }

    private Task<bool> ShowAboutAsync() =>
        _dialogs.ShowDialogAsync(new AboutViewModel(_version.InformationalVersion, _shell));
}