using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.App.Operations.Abstractions;
using QMM.App.Operations.Models;
using QMM.App.Queue.Abstractions;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.Operations.Models;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IWorkshopAddQueue" /> over <see cref="IOperationGuard" />, <see cref="IAddToQueueWorkflow" /> and
/// <see cref="IRequiredItemsCheck" />. Keeps the chain of its owner's Adds, so it is transient: one per browser.
/// </summary>
public sealed class WorkshopAddQueue : IWorkshopAddQueue
{
    private readonly IOperationGuard _guard;
    private readonly IAddToQueueWorkflow _addWorkflow;
    private readonly IRequiredItemsCheck _requiredItems;
    private readonly IDownloadQueue _queue;
    private readonly ILogger<WorkshopAddQueue> _logger;

    // The Add that runs now and every Add waiting behind it, so a second badge clicked while the first is still
    // running (guard, Steam's details, required items) waits its turn instead of being lost.
    private Task _adds = Task.CompletedTask;
    private int _waitingAdds;

    public WorkshopAddQueue(
        IOperationGuard guard,
        IAddToQueueWorkflow addWorkflow,
        IRequiredItemsCheck requiredItems,
        IDownloadQueue queue,
        ILogger<WorkshopAddQueue> logger)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(addWorkflow);
        ArgumentNullException.ThrowIfNull(requiredItems);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(logger);
        _guard = guard;
        _addWorkflow = addWorkflow;
        _requiredItems = requiredItems;
        _queue = queue;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? IsBusyChanged;

    /// <inheritdoc />
    public bool IsBusy => _waitingAdds > 0;

    // Everything runs on the UI thread, so the chain needs no lock.
    /// <inheritdoc />
    public Task AddAsync(
        ulong id,
        Uri? url,
        IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> required,
        Action<string?> showNotice)
    {
        ArgumentNullException.ThrowIfNull(required);
        ArgumentNullException.ThrowIfNull(showNotice);
        if (_waitingAdds > 0 && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Workshop item {WorkshopId} waits its turn behind {WaitingAdds} Add(s) from the Workshop browser",
                id,
                _waitingAdds);
        }

        _waitingAdds++;
        IsBusyChanged?.Invoke(this, EventArgs.Empty);
        var run = RunAfterAsync(_adds, id, url, required, showNotice);

        // The chain only orders the Adds: a failed one is the caller's to see, and the next one still runs.
        _adds = run;
        return run;
    }

    private async Task RunAfterAsync(
        Task previous,
        ulong id,
        Uri? url,
        IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> required,
        Action<string?> showNotice)
    {
        try
        {
            // Only waits for the previous Add: its failure was the previous caller's to see.
            await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
            await AddOneItemAsync(id, url, required, showNotice);
        }
        finally
        {
            _waitingAdds--;
            IsBusyChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task AddOneItemAsync(
        ulong id,
        Uri? url,
        IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> required,
        Action<string?> showNotice)
    {
        if (await _guard.EnsureAsync(Operation.AddFromWorkshop) != GuardDecision.Proceed)
        {
            return;
        }

        var text = url?.AbsoluteUri ?? id.ToString(CultureInfo.InvariantCulture);
        var result = await _addWorkflow.AddInputsAsync([new ClassifiedInput(text, ModInputKind.Workshop, WorkshopId: id)]);
        var notice = result.Notice;

        // A page seen in this window gives the list; a tile's item or a collection's items are read over HTTP. An
        // item that was already queued is still offered its page's list.
        IReadOnlyList<QueueEntry> check = result.AddedWorkshopEntries.Count > 0
            ? result.AddedWorkshopEntries
            : required.ContainsKey(id) ? [.. _queue.Entries.Where(entry => entry.WorkshopId == id)] : [];
        if (await _requiredItems.CheckAsync(check, required) is { Length: > 0 } added)
        {
            notice = string.IsNullOrEmpty(notice) ? added : $"{notice} {added}";
        }

        showNotice(notice);
    }
}