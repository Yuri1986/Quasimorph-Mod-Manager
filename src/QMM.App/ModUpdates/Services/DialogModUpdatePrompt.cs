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
public sealed class DialogModUpdatePrompt(
    IDialogService dialogs,
    IModDisplayFormatter formatter,
    IShellLauncher shell,
    ILogger<DialogModUpdatePrompt> logger) : IModUpdatePrompt
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ModUpdateCandidate>> ChooseAsync(IReadOnlyList<ModUpdateCandidate> updates)
    {
        ArgumentNullException.ThrowIfNull(updates);
        if (updates.Count == 0)
        {
            return [];
        }

        var items = updates
            .Select((update, index) => new ModUpdateItemViewModel(update, formatter.FormatSource(update.Mod.Source), index, OpenAsync))
            .ToList();
        return await dialogs.ShowDialogAsync(new ModUpdatesDialogViewModel(items)) ?? [];
    }

    private async Task OpenAsync(Uri url)
    {
        try
        {
            await shell.OpenUrlAsync(url, CancellationToken.None);
        }
        catch (ShellLaunchException exception)
        {
            logger.LogError(exception, "Couldn't open {Url}", url);
            await dialogs.ShowErrorAsync("Can't open the page", exception.Message, ["Close"]);
        }
    }
}