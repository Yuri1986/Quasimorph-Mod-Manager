using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IPageOpener" /> through the shell launcher.
/// </summary>
public sealed class PageOpener : IPageOpener
{
    private readonly IShellLauncher _shell;
    private readonly IDialogService _dialogs;
    private readonly ILogger<PageOpener> _logger;

    public PageOpener(IShellLauncher shell, IDialogService dialogs, ILogger<PageOpener> logger)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _shell = shell;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task OpenAsync(Uri page, string description)
    {
        try
        {
            await _shell.OpenUrlAsync(page, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ShellLaunchException or ArgumentException)
        {
            _logger.LogWarning(exception, "Couldn't open {Page}", page);
            await _dialogs.ShowErrorAsync($"Can't open {description}", exception.Message, ["Close"]);
        }
    }
}