using QMM.App.WorkshopBrowser.Abstractions;
using QMM.Core.WorkshopBrowser.Models;

namespace QMM.Tests.Common.WorkshopBrowser.Services;

/// <summary>
/// Passes every Add to the <see cref="IWorkshopAddQueue" /> it wraps and keeps the Add's task, so a test can wait for
/// the Adds the page's messages start without awaiting them.
/// </summary>
public sealed class RecordingWorkshopAddQueue : IWorkshopAddQueue
{
    private static readonly TimeSpan FailAfter = TimeSpan.FromSeconds(10);

    private readonly IWorkshopAddQueue _inner;
    private readonly List<Task> _started = [];

    public RecordingWorkshopAddQueue(IWorkshopAddQueue inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    /// <inheritdoc />
    public event EventHandler? IsBusyChanged
    {
        add => _inner.IsBusyChanged += value;
        remove => _inner.IsBusyChanged -= value;
    }

    /// <inheritdoc />
    public bool IsBusy => _inner.IsBusy;

    /// <summary>
    /// The task of every Add, in the order they came.
    /// </summary>
    public IReadOnlyList<Task> Started => _started;

    /// <inheritdoc />
    public Task AddAsync(
        ulong id,
        Uri? url,
        IReadOnlyDictionary<ulong, IReadOnlyList<WorkshopRequiredItem>> required,
        Action<string?> showNotice)
    {
        var add = _inner.AddAsync(id, url, required, showNotice);
        _started.Add(add);
        return add;
    }

    /// <summary>
    /// Waits until every Add started so far has ended, a failed one included (its failure is the view model's to
    /// see); throws <see cref="TimeoutException" /> when one is still running after 10 seconds.
    /// </summary>
    public Task WhenAllEndedAsync() =>
        Task.WhenAll(_started.Select(add => add.ContinueWith(_ => { }, TaskScheduler.Default))).WaitAsync(FailAfter);
}