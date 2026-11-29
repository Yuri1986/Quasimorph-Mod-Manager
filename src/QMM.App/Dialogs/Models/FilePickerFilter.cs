namespace QMM.App.Dialogs.Models;

/// <summary>
/// A file type offered by a file picker.
/// </summary>
/// <param name="Name">The name shown to the user, for example "Archives".</param>
/// <param name="Patterns">Glob patterns, for example <c>*.zip</c>.</param>
public sealed record FilePickerFilter(string Name, IReadOnlyList<string> Patterns);