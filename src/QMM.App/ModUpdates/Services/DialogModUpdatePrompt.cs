using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.ModUpdates.Abstractions;
using QMM.App.ModUpdates.ViewModels;
using QMM.Core.ModUpdates.Models;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;

namespace QMM.App.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdatePrompt" /> that shows <see cref="ModUpdatesDialogViewModel" />. Change notes open in the system
/// browser; a browser that can't be started is reported in an error dialog.
/// </summary>
public sealed class DialogModUpdatePrompt : IModUpdatePrompt
{
    private readonly IDialogService _dialogs;
    private readonly IModDisplayFormatter _formatter;
    private readonly IShellLauncher _shell;
    private readonly ILogger<DialogModUpdatePrompt> _logger;

    public DialogModUpdatePrompt(
        IDialogService dialogs,
        IModDisplayFormatter formatter,
        IShellLauncher shell,
        ILogger<DialogModUpdatePrompt> logger)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(logger);
        _dialogs = dialogs;
        _formatter = formatter;
        _shell = shell;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ModUpdateCandidate>> ChooseAsync(IReadOnlyList<ModUpdateCandidate> updates)
    {
        ArgumentNullException.ThrowIfNull(updates);
        if (updates.Count == 0)
        {
            return [];
        }

        var items = updates
            .Select((update, index) => new ModUpdateItemViewModel(update, _formatter.FormatSource(update.Mod.Source), index, OpenAsync))
            .ToList();
        return await _dialogs.ShowDialogAsync(new ModUpdatesDialogViewModel(items)) ?? [];
    }

    private async Task OpenAsync(Uri url)
    {
        try
        {
            await _shell.OpenUrlAsync(url, CancellationToken.None);
        }
        catch (ShellLaunchException exception)
        {
            _logger.LogError(exception, "Couldn't open {Url}", url);
            await _dialogs.ShowErrorAsync("Can't open the page", exception.Message, ["Close"]);
        }
    }
}