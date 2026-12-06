using QMM.App.Dialogs.Abstractions;
using QMM.App.Library.Abstractions;
using QMM.App.ModUpdates.Abstractions;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.App.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdatePrompt" /> that shows <see cref="ModUpdatesDialogViewModel" />. Change notes open in the system
/// browser through <see cref="IPageOpener" />, which reports a failure in an error dialog.
/// </summary>
public sealed class DialogModUpdatePrompt : IModUpdatePrompt
{
    /// <summary>
    /// What the error dialog calls a change notes page that can't be opened ("Can't open the page").
    /// </summary>
    public const string PageDescription = "the page";

    private readonly IDialogService _dialogs;
    private readonly IModDisplayFormatter _formatter;
    private readonly IPageOpener _pages;

    public DialogModUpdatePrompt(IDialogService dialogs, IModDisplayFormatter formatter, IPageOpener pages)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(pages);
        _dialogs = dialogs;
        _formatter = formatter;
        _pages = pages;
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
            .Select((update, index) => new ModUpdateItemViewModel(update, _formatter.FormatSource(update.Mod.Source), _formatter, index, OpenAsync))
            .ToList();
        return await _dialogs.ShowDialogAsync(new ModUpdatesDialogViewModel(items)) ?? [];
    }

    private Task OpenAsync(Uri url) => _pages.OpenAsync(url, PageDescription);
}