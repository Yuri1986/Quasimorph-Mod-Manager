using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Queue.Abstractions;
using QMM.App.Queue.Models;
using QMM.App.Queue.ViewModels;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.App.Queue.Services;

/// <summary>
/// <see cref="IAddToQueueWorkflow" /> on the operation guard, <see cref="AddByIdViewModel" />,
/// <see cref="IWorkshopCollectionExpander" />, <see cref="IWorkshopQueueCandidateResolver" />,
/// <see cref="IGitHubQueueCandidateResolver" /> and <see cref="IDownloadQueue" />. Collections are expanded first, with
/// an "Add missing only" / "Add all" choice per collection, so only items reach the resolver and the queue. GitHub
/// repositories are resolved after the Workshop items.
/// </summary>
public sealed class AddToQueueWorkflow : IAddToQueueWorkflow
{
    /// <summary>
    /// The title of the dialog that lists what couldn't be queued.
    /// </summary>
    public const string NotAddedTitle = "Some items weren't added";

    /// <summary>
    /// The title of the choice shown for each collection.
    /// </summary>
    public const string CollectionTitle = "Add a Workshop collection";

    /// <summary>
    /// Queues the collection's items that aren't installed (the default button).
    /// </summary>
    public const string AddMissingButton = "Add missing only";

    /// <summary>
    /// Queues every item of the collection.
    /// </summary>
    public const string AddAllButton = "Add all";

    /// <summary>
    /// Queues nothing from the collection.
    /// </summary>
    public const string CancelButton = "Cancel";

    /// <summary>
    /// The reason given for a collection inside a collection; <c>{0}</c> is the outer collection's ID.
    /// </summary>
    public const string NestedCollectionReason = "is a collection inside collection {0}; add it on its own to queue its items";

    private static readonly DialogChoice<CollectionChoice>[] CollectionChoices =
    [
        new(AddMissingButton, CollectionChoice.AddMissing),
        new(AddAllButton, CollectionChoice.AddAll),
        new(CancelButton, CollectionChoice.Cancel),
    ];

    private readonly IOperationGuard _guard;
    private readonly IDialogService _dialogs;
    private readonly IModInputClassifier _classifier;
    private readonly IWorkshopCollectionExpander _expander;
    private readonly IWorkshopQueueCandidateResolver _resolver;
    private readonly IGitHubQueueCandidateResolver _gitHubResolver;
    private readonly IDownloadQueue _queue;
    private readonly ILibraryLoader _library;
    private readonly IOperationTracker _tracker;
    private readonly ILogger<AddToQueueWorkflow> _logger;

    public AddToQueueWorkflow(
        IOperationGuard guard,
        IDialogService dialogs,
        IModInputClassifier classifier,
        IWorkshopCollectionExpander expander,
        IWorkshopQueueCandidateResolver resolver,
        IGitHubQueueCandidateResolver gitHubResolver,
        IDownloadQueue queue,
        ILibraryLoader library,
        IOperationTracker tracker,
        ILogger<AddToQueueWorkflow> logger)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(classifier);
        ArgumentNullException.ThrowIfNull(expander);
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(gitHubResolver);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _dialogs = dialogs;
        _classifier = classifier;
        _expander = expander;
        _resolver = resolver;
        _gitHubResolver = gitHubResolver;
        _queue = queue;
        _library = library;
        _tracker = tracker;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<AddToQueueResult?> AddAsync(CancellationToken cancellationToken = default)
    {
        var dialog = new AddByIdViewModel(_classifier);
        var inputs = await _dialogs.ShowDialogAsync(dialog);
        if (inputs is null || inputs.Count == 0)
        {
            return null;
        }

        var operation = inputs.Any(input => input.Kind == ModInputKind.Workshop) ? Operation.AddFromWorkshop : Operation.AddFromGitHub;
        if (await _guard.EnsureAsync(operation, cancellationToken) != GuardDecision.Proceed)
        {
            return null;
        }

        var added = await AddInputsAsync(inputs, cancellationToken);
        return new AddToQueueResult(added.Notice, dialog.DownloadNow, added.AddedWorkshopEntries);
    }

    /// <inheritdoc />
    public async Task<AddInputsResult> AddInputsAsync(
        IReadOnlyList<ClassifiedInput> inputs,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        var run = new AddRun();
        run.Rejected.AddRange(inputs
            .Where(input => input.Kind == ModInputKind.Rejected)
            .Select(input => new RejectedInput(input.Text, input.Reason ?? string.Empty)));
        var ids = inputs.Where(input => input.Kind == ModInputKind.Workshop).Select(input => input.WorkshopId!.Value).ToList();
        if (ids.Count > 0)
        {
            await AddWorkshopAsync(ids, run, cancellationToken);
        }

        var repositories = inputs.Where(input => input.Kind == ModInputKind.GitHub).ToList();
        if (repositories.Count > 0)
        {
            await AddGitHubAsync(repositories, run, cancellationToken);
        }

        if (run.Rejected.Count > 0)
        {
            await ReportRejectedAsync(run);
        }

        return new AddInputsResult(string.Join(" ", run.Notices), run.AddedWorkshop);
    }

    // Workshop IDs: collections expanded (asking which items to add), then one details check and the queue.
    private async Task AddWorkshopAsync(List<ulong> ids, AddRun run, CancellationToken cancellationToken)
    {
        // The collection questions are asked between the two tracked steps, so the busy indicator doesn't run
        // while a question waits for the user.
        WorkshopCollectionExpansion expansion;
        IReadOnlySet<ulong> installed = new HashSet<ulong>();
        using (_tracker.Begin("Checking the Workshop IDs for collections"))
        {
            expansion = await _expander.ExpandAsync(ids, cancellationToken);
            if (expansion.Collections.Count > 0)
            {
                installed = await InstalledWorkshopIdsAsync(cancellationToken);
            }
        }

        var collectionNotices = new List<string>();
        var itemIds = await ChooseCollectionItemsAsync(expansion, installed, run, collectionNotices);
        if (itemIds.Count > 0)
        {
            using (_tracker.Begin("Adding Workshop items to the download queue"))
            {
                var candidates = await _resolver.ResolveAsync(itemIds, cancellationToken);
                run.Rejected.AddRange(candidates.Rejected);
                var result = await _queue.AddAsync(candidates.Entries, cancellationToken);
                run.AddedWorkshop.AddRange(result.Added);
                AddNotices(result, run.Notices);

                if (candidates.Warning is not null)
                {
                    run.Notices.Add(candidates.Warning);
                }
            }
        }

        run.Notices.AddRange(collectionNotices);
        if (expansion.Warning is not null)
        {
            run.Notices.Add(expansion.Warning);
        }
    }

    // The expansion's items plus the items chosen from each collection; a collection inside a collection is rejected.
    private async Task<List<ulong>> ChooseCollectionItemsAsync(
        WorkshopCollectionExpansion expansion,
        IReadOnlySet<ulong> installed,
        AddRun run,
        List<string> collectionNotices)
    {
        var itemIds = new List<ulong>(expansion.ItemIds);
        foreach (var collection in expansion.Collections)
        {
            var chosen = await ChooseAsync(collection, installed);
            if (chosen is null)
            {
                collectionNotices.Add($"Collection {Id(collection.Id)} wasn't added.");
                continue;
            }

            itemIds.AddRange(chosen);
            run.Rejected.AddRange(collection.NestedCollectionIds.Select(nested => new RejectedInput(
                Id(nested),
                string.Format(CultureInfo.InvariantCulture, NestedCollectionReason, Id(collection.Id)))));
            if (chosen.Count == 0)
            {
                collectionNotices.Add($"Every item of collection {Id(collection.Id)} is already installed.");
            }
        }

        return itemIds;
    }

    private async Task AddGitHubAsync(List<ClassifiedInput> repositories, AddRun run, CancellationToken cancellationToken)
    {
        using (_tracker.Begin($"Adding {repositories.Count} GitHub repositories to the download queue"))
        {
            var candidates = await _gitHubResolver.ResolveAsync(repositories, cancellationToken);
            run.Rejected.AddRange(candidates.Rejected);
            AddNotices(await _queue.AddAsync(candidates.Entries, cancellationToken), run.Notices);
        }
    }

    private async Task ReportRejectedAsync(AddRun run)
    {
        var rejected = run.Rejected;
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Not queued: {RejectedInputs}", rejected.Select(item => item.Text).ToList());
        }

        run.Notices.Add(rejected.Count == 1 ? "1 item wasn't added." : $"{rejected.Count} items weren't added.");
        await _dialogs.ShowMessageAsync(
            NotAddedTitle,
            string.Join(DialogTexts.Paragraph, rejected.Select(item => $"{item.Text}: {item.Reason}")));
    }

    private static void AddNotices(QueueAddResult result, List<string> notices)
    {
        if (result.Added.Count > 0)
        {
            notices.Add($"Added {result.Added.Count} to the queue: {Titles(result.Added)}.");
        }

        if (result.AlreadyQueued.Count > 0)
        {
            notices.Add($"Already queued: {Titles(result.AlreadyQueued)}.");
        }
    }

    private static string Titles(IReadOnlyList<QueueEntry> entries) =>
        string.Join(", ", entries.Select(entry => entry.DisplayTitle));

    private static string Id(ulong id) => id.ToString(CultureInfo.InvariantCulture);

    private static string CollectionMessage(WorkshopCollection collection, int installedCount)
    {
        var count = collection.ItemIds.Count;
        var message = $"Workshop item {Id(collection.Id)} is a collection of {count} {(count == 1 ? "item" : "items")}. "
            + (installedCount == 0
                ? "None of them is installed yet."
                : installedCount == count
                ? "All of them are already installed."
                : $"{installedCount} of them {(installedCount == 1 ? "is" : "are")} already installed.");
        var nested = collection.NestedCollectionIds.Count;
        if (nested > 0)
        {
            message += DialogTexts.Paragraph + (nested == 1
                ? "It also holds 1 collection, which isn't added. Add it on its own to queue its items."
                : $"It also holds {nested} collections, which aren't added. Add them on their own to queue their items.");
        }

        return message;
    }

    /// <returns>The items to queue, or <see langword="null" /> when the user cancelled.</returns>
    private async Task<IReadOnlyList<ulong>?> ChooseAsync(WorkshopCollection collection, IReadOnlySet<ulong> installed)
    {
        var installedCount = collection.ItemIds.Count(installed.Contains);
        var choice = await _dialogs.ChooseAsync(
            DialogKind.Question,
            CollectionTitle,
            CollectionMessage(collection, installedCount),
            CollectionChoices);
        IReadOnlyList<ulong>? chosen = choice switch
        {
            CollectionChoice.AddAll => collection.ItemIds,
            CollectionChoice.AddMissing => [.. collection.ItemIds.Where(id => !installed.Contains(id))],
            _ => null,
        };
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Collection {WorkshopId}: {Choice}, {ItemCount} of {CollectionSize} items",
                collection.Id,
                CollectionChoices.First(button => button.Value == choice).Text,
                chosen?.Count ?? 0,
                collection.ItemIds.Count);
        }

        return chosen;
    }

    private async Task<IReadOnlySet<ulong>> InstalledWorkshopIdsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var snapshot = await _library.LoadAsync(cancellationToken);
            return snapshot.Mods
                .Select(mod => mod.Source)
                .OfType<WorkshopModSource>()
                .Select(source => source.WorkshopId)
                .ToHashSet();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't scan the mods folder to find the installed items of a collection");
            return new HashSet<ulong>();
        }
    }

    /// <summary>
    /// What one <see cref="AddInputsAsync" /> has collected so far.
    /// </summary>
    private sealed class AddRun
    {
        public List<RejectedInput> Rejected { get; } = [];

        public List<string> Notices { get; } = [];

        public List<QueueEntry> AddedWorkshop { get; } = [];
    }
}