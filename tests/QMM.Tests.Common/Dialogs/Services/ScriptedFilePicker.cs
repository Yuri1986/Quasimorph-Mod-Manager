using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;

namespace QMM.Tests.Common.Dialogs.Services;

/// <summary>
/// <see cref="IFilePickerService" /> that returns queued answers (<see langword="null" /> = cancelled when none is left).
/// </summary>
public sealed class ScriptedFilePicker : IFilePickerService
{
    private readonly Queue<string?> _answers = new();

    /// <summary>
    /// Queues the path the next picker returns.
    /// </summary>
    public ScriptedFilePicker Answer(string? path)
    {
        _answers.Enqueue(path);
        return this;
    }

    /// <inheritdoc />
    public Task<string?> PickFolderAsync(string title, string? startFolder = null) => Task.FromResult(Next());

    /// <inheritdoc />
    public Task<string?> PickFileAsync(string title, IReadOnlyList<FilePickerFilter> filters) =>
        Task.FromResult(Next());

    /// <inheritdoc />
    public Task<string?> SaveFileAsync(string title, string suggestedName, IReadOnlyList<FilePickerFilter> filters)
    {
        SuggestedNames.Add(suggestedName);
        WhileSaving?.Invoke();
        return Task.FromResult(Next());
    }

    /// <summary>
    /// Runs while a save picker is open, before it returns (to change state the caller reads afterwards).
    /// </summary>
    public Action? WhileSaving { get; set; }

    /// <summary>
    /// The file names each save picker suggested, in order.
    /// </summary>
    public List<string> SuggestedNames { get; } = [];

    private string? Next() => _answers.Count > 0 ? _answers.Dequeue() : null;
}