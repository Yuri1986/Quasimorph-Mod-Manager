using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.Queue.Models;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// An <see cref="IRequiredItemsCheck" /> that records the entries it was given and answers <see cref="Notice" />.
/// </summary>
public sealed class RecordingRequiredItemsCheck : IRequiredItemsCheck
{
    private readonly List<IReadOnlyList<QueueEntry>> _checked = [];

    /// <summary>
    /// The entries of each call, in order.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<QueueEntry>> Checked => _checked;

    /// <summary>
    /// The notice every call returns.
    /// </summary>
    public string? Notice { get; set; }

    /// <inheritdoc />
    public Task<string?> CheckAsync(
        IReadOnlyList<QueueEntry> added,
        IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>>? known = null,
        CancellationToken cancellationToken = default)
    {
        _checked.Add(added);
        return Task.FromResult(Notice);
    }
}