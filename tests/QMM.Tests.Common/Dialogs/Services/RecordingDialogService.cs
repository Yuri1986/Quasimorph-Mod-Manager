using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.Tests.Common.Dialogs.Models;

namespace QMM.Tests.Common.Dialogs.Services;

/// <summary>
/// <see cref="IDialogService" /> that shows nothing: it records every dialog and answers from a script, so view model
/// tests can assert dialogs.
/// </summary>
public sealed class RecordingDialogService : IDialogService
{
    private readonly List<RecordedDialog> _shown = [];
    private readonly Queue<object?> _answers = new();

    /// <summary>
    /// The dialogs shown, in order.
    /// </summary>
    public IReadOnlyList<RecordedDialog> Shown => _shown;

    /// <summary>
    /// Queues the answer to the next dialog: the button text for an error, <see langword="true" /> or
    /// <see langword="false" /> for a confirmation, the result for a custom dialog. Without a queued answer an error
    /// returns <see langword="null" />, a confirmation <see langword="false" /> and a custom dialog its default.
    /// </summary>
    public RecordingDialogService Answer(object? answer)
    {
        _answers.Enqueue(answer);
        return this;
    }

    /// <inheritdoc />
    public Task ShowMessageAsync(string title, string message)
    {
        _shown.Add(new RecordedDialog(DialogKind.Information, title, message, ["OK"], null));
        _ = NextAnswer();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<string?> ShowErrorAsync(string title, string message, IReadOnlyList<string> buttons)
    {
        _shown.Add(new RecordedDialog(DialogKind.Error, title, message, buttons, null));
        return Task.FromResult(NextAnswer() as string);
    }

    /// <inheritdoc />
    public Task<bool> ConfirmAsync(string title, string message, string confirmButton, string cancelButton)
    {
        _shown.Add(new RecordedDialog(DialogKind.Question, title, message, [confirmButton, cancelButton], null));
        return Task.FromResult(NextAnswer() is true);
    }

    /// <inheritdoc />
    public Task<TResult?> ShowDialogAsync<TResult>(DialogViewModel<TResult> viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _shown.Add(new RecordedDialog(null, viewModel.Title, null, [], viewModel));
        return Task.FromResult(NextAnswer() is TResult result ? result : default);
    }

    private object? NextAnswer() => _answers.Count > 0 ? _answers.Dequeue() : null;
}