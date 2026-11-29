using QMM.App.Dialogs.Models;

namespace QMM.Tests.Common.Dialogs.Models;

/// <summary>
/// A dialog that <c>RecordingDialogService</c> was asked to show.
/// </summary>
/// <param name="Kind">Information, error or question; <see langword="null" /> for a custom dialog.</param>
/// <param name="Title">The dialog's title.</param>
/// <param name="Message">The message, or <see langword="null" /> for a custom dialog.</param>
/// <param name="Buttons">The buttons offered, empty for a custom dialog.</param>
/// <param name="ViewModel">The custom dialog's view model, or <see langword="null" />.</param>
public sealed record RecordedDialog(
    DialogKind? Kind,
    string Title,
    string? Message,
    IReadOnlyList<string> Buttons,
    object? ViewModel);