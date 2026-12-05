using QMM.App.Queue.Abstractions;
using QMM.App.Queue.Models;
using QMM.Core.Queue.Models;

namespace QMM.Tests.Common.Queue.Services;

/// <summary>
/// An <see cref="IAddToQueueWorkflow" /> that records its calls and answers <see cref="Notice" />.
/// </summary>
public sealed class ScriptedAddToQueueWorkflow : IAddToQueueWorkflow
{
    private readonly List<IReadOnlyList<ClassifiedInput>> _inputs = [];

    /// <summary>
    /// How many times <see cref="AddAsync" /> ran.
    /// </summary>
    public int AddCalls { get; private set; }

    /// <summary>
    /// The inputs of each <see cref="AddInputsAsync" /> call, in order.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<ClassifiedInput>> Inputs => _inputs;

    /// <summary>
    /// The notice every call returns; <see langword="null" /> (the default) as if the dialog was cancelled.
    /// </summary>
    public string? Notice { get; set; }

    /// <summary>
    /// Whether <see cref="AddAsync" /> answers as if "Add and download all" was clicked.
    /// </summary>
    public bool DownloadNow { get; set; }

    /// <summary>
    /// The Workshop entries every call reports as added.
    /// </summary>
    public List<QueueEntry> AddedEntries { get; } = [];

    /// <inheritdoc />
    public Task<AddToQueueResult?> AddAsync(CancellationToken cancellationToken = default)
    {
        AddCalls++;
        return Task.FromResult(Notice is null ? null : new AddToQueueResult(Notice, DownloadNow, [.. AddedEntries]));
    }

    /// <inheritdoc />
    public async Task<string> AddInputsAsync(IReadOnlyList<ClassifiedInput> inputs, CancellationToken cancellationToken = default) =>
        (await AddInputsWithEntriesAsync(inputs, cancellationToken)).Notice;

    /// <inheritdoc />
    public Task<AddInputsResult> AddInputsWithEntriesAsync(
        IReadOnlyList<ClassifiedInput> inputs,
        CancellationToken cancellationToken = default)
    {
        AddCalls++;
        _inputs.Add(inputs);
        return Task.FromResult(new AddInputsResult(Notice ?? string.Empty, [.. AddedEntries]));
    }
}