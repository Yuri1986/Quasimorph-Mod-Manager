using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;

namespace QMM.Tests.Common.Dialogs.Services;

/// <summary>
/// <see cref="IFilePickerService" /> that returns queued answers (<see langword="null" /> = cancelled when none is left).
/// </summary>
public sealed class ScriptedFilePicker : IFilePickerService
{
    private readonly Queue<string?> _answers = new();
    private readonly Queue<IReadOnlyList<string>> _fileLists = new();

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
    /// <remarks>Returns the next answer as a one-file list, or nothing when it is <see langword="null" />, unless
    /// <see cref="AnswerFiles" /> queued a list.</remarks>
    public Task<IReadOnlyList<string>> PickFilesAsync(string title, IReadOnlyList<FilePickerFilter> filters)
    {
        return _fileLists.Count > 0
            ? Task.FromResult(_fileLists.Dequeue())
            : Task.FromResult<IReadOnlyList<string>>(Next() is { } path ? [path] : []);
    }

    /// <summary>
    /// Queues the paths the next multi-file picker returns.
    /// </summary>
    public ScriptedFilePicker AnswerFiles(params IReadOnlyList<string> paths)
    {
        _fileLists.Enqueue(paths);
        return this;
    }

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