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
    /// Runs as each dialog is shown, for example to see whether an operation was still tracked as running.
    /// </summary>
    public Action<RecordedDialog>? Showing { get; set; }

    /// <summary>
    /// Queues the answer to the next dialog: the button text or the value for a choice, <see langword="true" /> or
    /// <see langword="false" /> for a confirmation, the result for a custom dialog. Without a queued answer a choice
    /// returns its last (cancel) value, a confirmation <see langword="false" /> and a custom dialog its default.
    /// </summary>
    public RecordingDialogService Answer(object? answer)
    {
        _answers.Enqueue(answer);
        return this;
    }

    /// <summary>
    /// Queues an answer to the next dialog that is computed from its view model, for example by ticking checkboxes and
    /// returning the view model's result.
    /// </summary>
    public RecordingDialogService AnswerDialog<TViewModel>(Func<TViewModel, object?> answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        _answers.Enqueue(new Func<object, object?>(viewModel => answer((TViewModel)viewModel)));
        return this;
    }

    /// <inheritdoc />
    public Task ShowMessageAsync(string title, string message)
    {
        Record(new RecordedDialog(DialogKind.Information, title, message, ["OK"], null));
        _ = NextAnswer();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ShowErrorAsync(string title, string message)
    {
        Record(new RecordedDialog(DialogKind.Error, title, message, [DialogTexts.CloseButton], null));
        _ = NextAnswer();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    /// <remarks>
    /// The recorded dialog carries the <see cref="MessageDialogViewModel" /> that would be shown. The queued answer may
    /// be a choice's value or its button text; anything else answers the last (cancel) choice.
    /// </remarks>
    public Task<TChoice> ChooseAsync<TChoice>(
        DialogKind kind,
        string title,
        string message,
        IReadOnlyList<DialogChoice<TChoice>> choices,
        DialogDefaultButton defaultButton = DialogDefaultButton.First)
    {
        ArgumentNullException.ThrowIfNull(choices);
        var texts = choices.Select(choice => choice.Text).ToList();
        Record(new RecordedDialog(kind, title, message, texts, new MessageDialogViewModel(kind, title, message, texts, defaultButton)));
        var answer = NextAnswer();
        var chosen = choices.FirstOrDefault(choice => answer is string text ? choice.Text == text : Equals(choice.Value, answer))
            ?? choices[^1];
        return Task.FromResult(chosen.Value);
    }

    /// <inheritdoc />
    public Task<bool> ConfirmAsync(string title, string message, string confirmButton, string cancelButton)
    {
        Record(new RecordedDialog(DialogKind.Question, title, message, [confirmButton, cancelButton], null));
        return Task.FromResult(NextAnswer() is true);
    }

    /// <inheritdoc />
    public Task<TResult?> ShowDialogAsync<TResult>(DialogViewModel<TResult> viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        Record(new RecordedDialog(null, viewModel.Title, null, [], viewModel));
        var answer = NextAnswer();
        if (answer is Func<object, object?> compute)
        {
            answer = compute(viewModel);
        }

        return Task.FromResult(answer is TResult result ? result : default);
    }

    private void Record(RecordedDialog dialog)
    {
        _shown.Add(dialog);
        Showing?.Invoke(dialog);
    }

    private object? NextAnswer() => _answers.Count > 0 ? _answers.Dequeue() : null;
}