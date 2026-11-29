using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IFolderOpener" /> through <see cref="IShellLauncher" />.
/// </summary>
public sealed class FolderOpener(IShellLauncher shell, IDialogService dialogs, ILogger<FolderOpener> logger)
    : IFolderOpener
{
    /// <inheritdoc />
    public async Task OpenAsync(string folder, string description)
    {
        try
        {
            await shell.OpenFolderAsync(folder, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ShellLaunchException or IOException or ArgumentException)
        {
            logger.LogWarning(exception, "Couldn't open {Folder}", folder);
            await dialogs.ShowErrorAsync($"Can't open {description}", exception.Message, ["Close"]);
        }
    }
}