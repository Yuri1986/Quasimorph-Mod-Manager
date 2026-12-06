using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;

namespace QMM.App.Dialogs.Services;

/// <summary>
/// <see cref="IDialogService" /> that shows each dialog's registered view in a modal <see cref="DialogWindow" />.
/// </summary>
public sealed class AvaloniaDialogService : IDialogService
{
    private const string OkButton = "OK";

    private readonly IViewFactory _views;
    private readonly IWindowOwnerProvider _owners;

    public AvaloniaDialogService(IViewFactory views, IWindowOwnerProvider owners)
    {
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(owners);
        _views = views;
        _owners = owners;
    }

    /// <inheritdoc />
    public Task ShowMessageAsync(string title, string message) =>
        ShowDialogAsync(new MessageDialogViewModel(DialogKind.Information, title, message, [OkButton]));

    /// <inheritdoc />
    public Task<string?> ShowErrorAsync(string title, string message, IReadOnlyList<string> buttons) =>
        ShowDialogAsync(new MessageDialogViewModel(DialogKind.Error, title, message, buttons));

    /// <inheritdoc />
    public async Task<bool> ConfirmAsync(string title, string message, string confirmButton, string cancelButton)
    {
        var dialog = new MessageDialogViewModel(DialogKind.Question, title, message, [confirmButton, cancelButton]);
        var clicked = await ShowDialogAsync(dialog);
        return clicked == confirmButton;
    }

    /// <inheritdoc />
    public async Task<TResult?> ShowDialogAsync<TResult>(DialogViewModel<TResult> viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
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