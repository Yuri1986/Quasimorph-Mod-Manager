using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IPageOpener" /> through <see cref="IShellLauncher.OpenUrlAsync" />, which refuses an address it doesn't
/// open (<see cref="ArgumentException" />) and reports a browser that can't be started
/// (<see cref="ShellLaunchException" />).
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
        if (await TryOpenAsync(page) is { } error)
        {
            await _dialogs.ShowErrorAsync($"Can't open {description}", error);
        }
    }

    /// <inheritdoc />
    public async Task<string?> TryOpenAsync(Uri page)
    {
        try
        {
            await _shell.OpenUrlAsync(page, CancellationToken.None);
            return null;
        }
        catch (Exception exception) when (exception is ShellLaunchException or ArgumentException)
        {
            _logger.LogWarning(exception, "Couldn't open {Page}", page);
            return exception.Message;
        }
    }
}