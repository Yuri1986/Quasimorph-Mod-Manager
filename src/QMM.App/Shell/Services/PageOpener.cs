using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Shell.Abstractions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IPageOpener" /> through <see cref="IShellLauncher.OpenUrlAsync" />, which refuses an address it doesn't
/// open; a failure (see <see cref="ShellOpenerBase" />) is shown in an error dialog or returned.
/// </summary>
public sealed class PageOpener : ShellOpenerBase, IPageOpener
{
    private readonly IShellLauncher _shell;
    private readonly IDialogService _dialogs;

    public PageOpener(IShellLauncher shell, IDialogService dialogs, ILogger<PageOpener> logger)
        : base(logger)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(dialogs);
        _shell = shell;
        _dialogs = dialogs;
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
    public Task<string?> TryOpenAsync(Uri page) =>
        TryOpenAsync(() => _shell.OpenUrlAsync(page, CancellationToken.None), page);
}