using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Shell.Abstractions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IFolderOpener" /> through <see cref="IShellLauncher.OpenFolderAsync" />; a failure (see
/// <see cref="ShellOpenerBase" />) is shown in an error dialog.
/// </summary>
public sealed class FolderOpener : ShellOpenerBase, IFolderOpener
{
    private readonly IShellLauncher _shell;
    private readonly IDialogService _dialogs;

    public FolderOpener(IShellLauncher shell, IDialogService dialogs, ILogger<FolderOpener> logger)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(dialogs);
        _shell = shell;
        _dialogs = dialogs;
    }

    /// <inheritdoc />
    public async Task OpenAsync(string folder, string description)
    {
        if (await TryOpenAsync(() => _shell.OpenFolderAsync(folder, CancellationToken.None), folder) is { } error)
        {
            await _dialogs.ShowErrorAsync($"Can't open {description}", error);
        }
    }
}