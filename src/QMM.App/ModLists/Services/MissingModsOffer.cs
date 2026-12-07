using System.Globalization;
using System.Text;

using QMM.App.Dialogs.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.App.Queue.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.App.ModLists.Services;

/// <summary>
/// <see cref="IMissingModsOffer" /> that asks in a dialog and queues through <see cref="IAddToQueueWorkflow" />, so
/// Steam's details and the app check apply as to any added mod. Holds no state.
/// </summary>
public sealed class MissingModsOffer : IMissingModsOffer
{
    private readonly IModListComposer _composer;
    private readonly IDialogService _dialogs;
    private readonly IShortListFormatter _shortList;
    private readonly IModInputClassifier _classifier;
    private readonly IAddToQueueWorkflow _queue;
    private readonly IModPageLinks _pageLinks;

    public MissingModsOffer(
        IModListComposer composer,
        IDialogService dialogs,
        IShortListFormatter shortList,
        IModInputClassifier classifier,
        IAddToQueueWorkflow queue,
        IModPageLinks pageLinks)
    {
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(shortList);
        ArgumentNullException.ThrowIfNull(classifier);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(pageLinks);
        _composer = composer;
        _dialogs = dialogs;
        _shortList = shortList;
        _classifier = classifier;
        _queue = queue;
        _pageLinks = pageLinks;
    }

    /// <inheritdoc />
    public async Task OfferAsync(ModList list, IReadOnlyList<InstalledMod> installed)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(installed);
        var missing = _composer.Missing(list, installed);
        if (missing.Count == 0)
        {
            return;
        }

        var downloadable = missing.Where(entry => entry.CanDownload).ToList();
        var message = new StringBuilder(string.Create(
            CultureInfo.CurrentCulture,
            $"{Mods(missing.Count)} of “{list.Name}” {(missing.Count == 1 ? "isn't" : "aren't")} installed:"));
        foreach (var line in _shortList.Lines([.. missing.Select(Describe)]))
        {
            message.Append('\n').Append(line);
        }

        if (downloadable.Count == 0)
        {
            await _dialogs.ShowMessageAsync("Mods missing", message.ToString());
            return;
        }

        message.Append(CultureInfo.CurrentCulture, $"\n\nQueue {(downloadable.Count == 1 ? "the one" : $"the {downloadable.Count}")} QMM can download? They join the Active list once installed.");
        if (!await _dialogs.ConfirmAsync("Mods missing", message.ToString(), "Queue for download", "Not now"))
        {
            return;
        }

        var inputs = _classifier.Classify(string.Join("\n", downloadable.Select(QueueInput)))
            .Where(input => input.Kind != ModInputKind.Rejected)
            .ToList();
        await _queue.AddInputsAsync(inputs);
    }

    private static string Mods(int count) =>
        count == 1 ? "1 mod" : string.Create(CultureInfo.CurrentCulture, $"{count} mods");

    private static string Describe(ModListEntry entry)
    {
        var title = entry.Title ?? entry.UniqueModName;
        return entry switch
        {
            { WorkshopId: { } id } => string.Create(CultureInfo.CurrentCulture, $"{title} (Workshop {id})"),
            { GitHubRepository: { } repository } => $"{title} (GitHub {repository})",
            _ => $"{title} (installed by hand, QMM can't download it)",
        };
    }

    // A GitHub entry's repository is "owner/repo" (checked when the list was read).
    private string QueueInput(ModListEntry entry)
    {
        if (entry.WorkshopId is { } id)
        {
            return id.ToString(CultureInfo.InvariantCulture);
        }

        var parts = entry.GitHubRepository!.Split('/', 2);
        return _pageLinks.GitHubRepositoryPage(parts[0], parts[1]).AbsoluteUri;
    }
}