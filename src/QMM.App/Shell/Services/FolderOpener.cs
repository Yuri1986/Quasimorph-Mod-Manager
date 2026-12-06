using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IFolderOpener" /> through <see cref="IShellLauncher.OpenFolderAsync" />, which refuses an empty or
/// invalid path (<see cref="ArgumentException" />), reports a missing folder or an unusable path
/// (<see cref="IOException" />) and a file manager that can't be started (<see cref="ShellLaunchException" />).
/// </summary>
public sealed class FolderOpener : IFolderOpener
{
    private readonly IShellLauncher _shell;
    private readonly IDialogService _dialogs;
    private readonly ILogger<FolderOpener> _logger;

    public FolderOpener(IShellLauncher shell, IDialogService dialogs, ILogger<FolderOpener> logger)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _shell = shell;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task OpenAsync(string folder, string description)
    {
        try
        {
            await _shell.OpenFolderAsync(folder, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ShellLaunchException or IOException or ArgumentException)
        {
            _logger.LogWarning(exception, "Couldn't open {Folder}", folder);
            await _dialogs.ShowErrorAsync($"Can't open {description}", exception.Message);
        }
    }
}