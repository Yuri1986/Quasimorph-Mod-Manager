using System.Globalization;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Queue.Abstractions;
using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.Queue.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.App.WorkshopBrowser.Services;

/// <summary>
/// <see cref="IRequiredItemsOffer" />: a confirmation that lists the missing items, then
/// <see cref="IAddToQueueWorkflow.AddInputsAsync" />, so Steam's details and the app check apply to them as to any
/// other item.
/// </summary>
public sealed class RequiredItemsOffer : IRequiredItemsOffer
{
    /// <summary>
    /// The question's title.
    /// </summary>
    public const string Title = "Required items";

    /// <summary>
    /// The button that queues the missing items.
    /// </summary>
    public const string QueueButton = "Queue them";

    /// <summary>
    /// The button that queues nothing more.
    /// </summary>
    public const string SkipButton = "Not now";

    private readonly IInstalledWorkshopItems _installed;
    private readonly IDownloadQueue _queue;
    private readonly IDialogService _dialogs;
    private readonly IAddToQueueWorkflow _addWorkflow;

    public RequiredItemsOffer(
        IInstalledWorkshopItems installed,
        IDownloadQueue queue,
        IDialogService dialogs,
        IAddToQueueWorkflow addWorkflow)
    {
        ArgumentNullException.ThrowIfNull(installed);
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(addWorkflow);
        _installed = installed;
        _queue = queue;
        _dialogs = dialogs;
        _addWorkflow = addWorkflow;
    }

    /// <inheritdoc />
    public async Task<string?> OfferAsync(
        IReadOnlyList<string> neededBy,
        IReadOnlyList<WorkshopRequiredItem> required,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(neededBy);
        ArgumentNullException.ThrowIfNull(required);
        var installedIds = _installed.Ids;
        var queuedIds = _queue.Entries.Select(entry => entry.WorkshopId).OfType<ulong>().ToHashSet();
        var missing = required
            .Where(item => !installedIds.Contains(item.Id) && !queuedIds.Contains(item.Id))
            .DistinctBy(item => item.Id)
            .ToList();
        if (missing.Count == 0)
        {
            return null;
        }

        var lines = string.Join(Environment.NewLine, missing.Select(item => "• " + Describe(item)));
        var message = $"{Subject(neededBy)} these Workshop items, which aren't installed or queued:"
            + $"{DialogTexts.Paragraph}{lines}{DialogTexts.Paragraph}Queue them too?";
        if (!await _dialogs.ConfirmAsync(Title, message, QueueButton, SkipButton))
        {
            return null;
        }

        var inputs = missing
            .Select(item => new ClassifiedInput(Text(item.Id), ModInputKind.Workshop, WorkshopId: item.Id))
            .ToList();
        return (await _addWorkflow.AddInputsAsync(inputs, cancellationToken)).Notice;
    }

    // "Better Inventory needs", "A and B need", "A, B and 3 more mods need".
    private static string Subject(IReadOnlyList<string> titles) => titles.Count switch
    {
        0 => "The added mod needs",
        1 => $"{titles[0]} needs",
        2 => $"{titles[0]} and {titles[1]} need",
        3 => $"{titles[0]}, {titles[1]} and {titles[2]} need",
        _ => string.Create(CultureInfo.InvariantCulture, $"{titles[0]}, {titles[1]} and {titles.Count - 2} more mods need"),
    };

    private static string Text(ulong id) => id.ToString(CultureInfo.InvariantCulture);

    private static string Describe(WorkshopRequiredItem item) =>
        string.IsNullOrWhiteSpace(item.Title) ? $"Workshop item {Text(item.Id)}" : $"{item.Title} ({Text(item.Id)})";
}