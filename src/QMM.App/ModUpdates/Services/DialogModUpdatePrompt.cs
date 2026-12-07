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
    private readonly IDialogService _dialogs;
    private readonly IModLabelFormatter _labels;
    private readonly ILocalTimeFormatter _times;
    private readonly IPageOpener _pages;

    public DialogModUpdatePrompt(IDialogService dialogs, IModLabelFormatter labels, ILocalTimeFormatter times, IPageOpener pages)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(times);
        ArgumentNullException.ThrowIfNull(pages);
        _dialogs = dialogs;
        _labels = labels;
        _times = times;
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
            .Select((update, index) => new ModUpdateItemViewModel(update, _labels.FormatSource(update.Mod.Source), _times, index, OpenAsync))
            .ToList();
        return await _dialogs.ShowDialogAsync(new ModUpdatesDialogViewModel(items)) ?? [];
    }

    private Task OpenAsync(Uri url) => _pages.OpenAsync(url, IPageOpener.UnnamedPageDescription);
}