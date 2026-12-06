namespace QMM.App.Dialogs.Models;

/// <summary>
/// One item of a batch that failed, shown as "<see cref="Title" />: <see cref="Error" />".
/// </summary>
/// <param name="Title">The item's name.</param>
/// <param name="Error">Why it failed.</param>
public sealed record BatchFailure(string Title, string Error);