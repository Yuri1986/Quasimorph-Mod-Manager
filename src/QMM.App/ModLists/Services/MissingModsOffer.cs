using System.Globalization;
using System.Text;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.Models;
using QMM.App.Queue.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Models;
using QMM.Core.Queue.Models;

namespace QMM.App.ModLists.Services;

/// <summary>
/// <see cref="IMissingModsOffer" /> that asks in a dialog and queues through <see cref="IAddToQueueWorkflow" />, so
/// Steam's details and the app check apply as to any added mod. "Remove from list" is only answered here: the caller
/// changes the list. Holds no state.
/// </summary>
public sealed class MissingModsOffer : IMissingModsOffer
{
    private const string Title = "Mods missing";
    private const string RemoveButton = "Remove from list";

    private readonly IModListComposer _composer;
    private readonly IDialogService _dialogs;
    private readonly IShortListFormatter _shortList;
    private readonly IGitHubUrls _gitHubUrls;
    private readonly IAddToQueueWorkflow _queue;
    private readonly IModPageLinks _pageLinks;

    public MissingModsOffer(
        IModListComposer composer,
        IDialogService dialogs,
        IShortListFormatter shortList,
        IGitHubUrls gitHubUrls,
        IAddToQueueWorkflow queue,
        IModPageLinks pageLinks)
    {
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(shortList);
        ArgumentNullException.ThrowIfNull(gitHubUrls);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(pageLinks);
        _composer = composer;
        _dialogs = dialogs;
        _shortList = shortList;
        _gitHubUrls = gitHubUrls;
        _queue = queue;
        _pageLinks = pageLinks;
    }

    /// <inheritdoc />
    public async Task<MissingModsAnswer> OfferAsync(ModList list, IReadOnlyList<InstalledMod> installed)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(installed);
        var missing = _composer.Missing(list, installed);
        if (missing.Count == 0)
        {
            return new MissingModsAnswer(MissingModsChoice.NothingMissing, missing);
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
            // Only a notice: Enter and closing the window both mean OK, so neither removes entries by accident.
            var kept = await _dialogs.ChooseAsync(
                DialogKind.Information,
                Title,
                message.ToString(),
                [
                    new DialogChoice<MissingModsChoice>(RemoveButton, MissingModsChoice.RemoveFromList),
                    new DialogChoice<MissingModsChoice>(DialogTexts.OkButton, MissingModsChoice.Keep),
                ],
                DialogDefaultButton.Last);
            return new MissingModsAnswer(kept, missing);
        }

        message.Append(CultureInfo.CurrentCulture, $"\n\nQueue {(downloadable.Count == 1 ? "the one" : $"the {downloadable.Count}")} QMM can download? They join the Active list once installed.");
        var choice = await _dialogs.ChooseAsync(
            DialogKind.Question,
            Title,
            message.ToString(),
            [
                new DialogChoice<MissingModsChoice>("Queue for download", MissingModsChoice.QueueForDownload),
                new DialogChoice<MissingModsChoice>(RemoveButton, MissingModsChoice.RemoveFromList),
                new DialogChoice<MissingModsChoice>("Not now", MissingModsChoice.Keep),
            ]);
        if (choice == MissingModsChoice.QueueForDownload)
        {
            var inputs = downloadable.Select(QueueInput).OfType<ClassifiedInput>().ToList();
            await _queue.AddInputsAsync(inputs);
        }

        return new MissingModsAnswer(choice, missing);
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

    // The queue input built from the entry's own fields, as the Add box would classify its ID or repository page. A
    // Workshop ID of 0 isn't one (the Add box's ID rule rejects it), so it gives none; a GitHub repository was checked
    // as owner/repo with the same rule when the list was read.
    private ClassifiedInput? QueueInput(ModListEntry entry) => entry switch
    {
        { WorkshopId: { } id } => id > 0
            ? new ClassifiedInput(id.ToString(CultureInfo.InvariantCulture), ModInputKind.Workshop, WorkshopId: id)
            : null,
        { GitHubRepository: { } repository } when _gitHubUrls.TryParseFullName(repository, out var reference) => new ClassifiedInput(
            _pageLinks.GitHubRepositoryPage(reference.Owner, reference.Repository).AbsoluteUri,
            ModInputKind.GitHub,
            GitHub: reference),
        _ => null,
    };
}