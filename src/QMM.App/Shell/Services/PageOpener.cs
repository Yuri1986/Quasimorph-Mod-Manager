using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IPageOpener" /> through the shell launcher.
/// </summary>
public sealed class PageOpener(IShellLauncher shell, IDialogService dialogs, ILogger<PageOpener> logger) : IPageOpener
{
    /// <inheritdoc />
    public async Task OpenAsync(Uri page, string description)
    {
        try
        {
            await shell.OpenUrlAsync(page, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ShellLaunchException or ArgumentException)
        {
            logger.LogWarning(exception, "Couldn't open {Page}", page);
            await dialogs.ShowErrorAsync($"Can't open {description}", exception.Message, ["Close"]);
        }
    }
}