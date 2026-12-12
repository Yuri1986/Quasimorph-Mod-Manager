using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;
using QMM.App.Threading.Abstractions;

namespace QMM.App.Dialogs.Services;

/// <summary>
/// <see cref="IDialogService" /> that shows each dialog's registered view in a modal <see cref="DialogWindow" />.
/// Every entry point runs on the UI thread through <see cref="IUiDispatcher" />, so Core code can ask from any thread.
/// </summary>
public sealed class AvaloniaDialogService : IDialogService
{
    private readonly IViewFactory _views;
    private readonly IWindowOwnerProvider _owners;
    private readonly IUiDispatcher _dispatcher;

    public AvaloniaDialogService(IViewFactory views, IWindowOwnerProvider owners, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(owners);
        ArgumentNullException.ThrowIfNull(dispatcher);
        _views = views;
        _owners = owners;
        _dispatcher = dispatcher;
    }

    /// <inheritdoc />
    public Task ShowMessageAsync(string title, string message) =>
        _dispatcher.InvokeAsync(() => ShowOnUiThreadAsync(new MessageDialogViewModel(DialogKind.Information, title, message, [DialogTexts.OkButton])));

    /// <inheritdoc />
    public Task ShowErrorAsync(string title, string message) =>
        _dispatcher.InvokeAsync(() => ShowOnUiThreadAsync(new MessageDialogViewModel(DialogKind.Error, title, message, [DialogTexts.CloseButton])));

    /// <inheritdoc />
    public Task<TChoice> ChooseAsync<TChoice>(
        DialogKind kind,
        string title,
        string message,
        IReadOnlyList<DialogChoice<TChoice>> choices,
        DialogDefaultButton defaultButton = DialogDefaultButton.First)
    {
        ArgumentNullException.ThrowIfNull(choices);
        return _dispatcher.InvokeAsync(async () =>
        {
            var dialog = new MessageDialogViewModel(kind, title, message, [.. choices.Select(choice => choice.Text)], defaultButton);
            var clicked = await ShowOnUiThreadAsync(dialog);
            return clicked is { } position ? choices[position].Value : choices[^1].Value;
        });
    }

    /// <inheritdoc />
    public Task<bool> ConfirmAsync(string title, string message, string confirmButton, string cancelButton) =>
        _dispatcher.InvokeAsync(async () =>
        {
            var dialog = new MessageDialogViewModel(DialogKind.Question, title, message, [confirmButton, cancelButton]);
            var clicked = await ShowOnUiThreadAsync(dialog);
            return clicked == 0;
        });

    /// <inheritdoc />
    public Task<TResult?> ShowDialogAsync<TResult>(DialogViewModel<TResult> viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        return _dispatcher.InvokeAsync(() => ShowOnUiThreadAsync(viewModel));
    }

    private async Task<TResult?> ShowOnUiThreadAsync<TResult>(DialogViewModel<TResult> viewModel)
    {
        var window = new DialogWindow { Title = viewModel.Title, Content = _views.Create(viewModel) };

        void OnCloseRequested(object? sender, EventArgs e) => window.Close();

        viewModel.CloseRequested += OnCloseRequested;
        try
        {
            var owner = _owners.GetOwner();
            if (owner is { IsVisible: true })
            {
                await window.ShowDialog(owner);
            }
            else
            {
                var closed = new TaskCompletionSource();
                window.Closed += (_, _) => closed.TrySetResult();
                window.Show();
                await closed.Task;
            }
        }
        finally
        {
            viewModel.CloseRequested -= OnCloseRequested;
        }

        return viewModel.Result;
    }
}