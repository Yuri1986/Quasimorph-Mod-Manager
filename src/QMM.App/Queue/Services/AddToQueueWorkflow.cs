using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Queue.Abstractions;
using QMM.App.Queue.ViewModels;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;

namespace QMM.App.Queue.Services;

/// <summary>
/// <see cref="IAddToQueueWorkflow" /> on the operation guard, <see cref="AddByIdViewModel" />,
/// <see cref="IWorkshopQueueCandidateResolver" />, <see cref="IGitHubQueueCandidateResolver" /> and
/// <see cref="IDownloadQueue" />. Collection expansion (F13b) joins here, before the items are resolved.
/// </summary>
public sealed class AddToQueueWorkflow(
    IOperationGuard guard,
    IDialogService dialogs,
    IModInputClassifier classifier,
    IWorkshopQueueCandidateResolver resolver,
    IGitHubQueueCandidateResolver gitHubResolver,
    IDownloadQueue queue,
    IOperationTracker tracker,
    ILogger<AddToQueueWorkflow> logger) : IAddToQueueWorkflow
{
    /// <summary>
    /// The title of the dialog that lists what couldn't be queued.
    /// </summary>
    public const string NotAddedTitle = "Some items weren't added";

    private static readonly string Paragraph = Environment.NewLine + Environment.NewLine;

    /// <inheritdoc />
    public async Task<string?> AddAsync(CancellationToken cancellationToken = default)
    {
        if (await guard.EnsureAsync(Operation.AddFromWorkshop, cancellationToken) != GuardDecision.Proceed)
        {
            return null;
        }

        var inputs = await dialogs.ShowDialogAsync(new AddByIdViewModel(classifier));
        return inputs is null || inputs.Count == 0 ? null : await AddInputsAsync(inputs, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<string> AddInputsAsync(IReadOnlyList<ClassifiedInput> inputs, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        var rejected = inputs
            .Where(input => input.Kind == ModInputKind.Rejected)
            .Select(input => new RejectedInput(input.Text, input.Reason ?? string.Empty))
            .ToList();
        var ids = inputs.Where(input => input.Kind == ModInputKind.Workshop).Select(input => input.WorkshopId!.Value).ToList();

        var notices = new List<string>();
        if (ids.Count > 0)
        {
            using (tracker.Begin($"Adding {ids.Count} items to the download queue"))
            {
                var candidates = await resolver.ResolveAsync(ids, cancellationToken);
                rejected.AddRange(candidates.Rejected);
                AddNotices(await queue.AddAsync(candidates.Entries, cancellationToken), notices);

                if (candidates.Warning is not null)
                {
                    notices.Add(candidates.Warning);
                }
            }
        }

        var repositories = inputs.Where(input => input.Kind == ModInputKind.GitHub).ToList();
        if (repositories.Count > 0)
        {
            using (tracker.Begin($"Adding {repositories.Count} GitHub repositories to the download queue"))
            {
                var candidates = await gitHubResolver.ResolveAsync(repositories, cancellationToken);
                rejected.AddRange(candidates.Rejected);
                AddNotices(await queue.AddAsync(candidates.Entries, cancellationToken), notices);
            }
        }

        if (rejected.Count > 0)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Not queued: {RejectedInputs}", rejected.Select(item => item.Text).ToList());
            }

            notices.Add(rejected.Count == 1 ? "1 item wasn't added." : $"{rejected.Count} items weren't added.");
            await dialogs.ShowMessageAsync(
                NotAddedTitle,
                string.Join(Paragraph, rejected.Select(item => $"{item.Text}: {item.Reason}")));
        }

        return string.Join(" ", notices);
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
}