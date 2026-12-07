namespace QMM.Core.ModLists.Models;

/// <summary>
/// The result of reading <c>modlists.json</c>.
/// </summary>
/// <param name="Document">The saved lists; <see cref="ModListsDocument.Empty" /> unless <paramref name="Status" /> is <see cref="ModListsLoadStatus.Loaded" />.</param>
/// <param name="Status">What happened.</param>
/// <param name="Problem">A message for the user when the file couldn't be used, otherwise <see langword="null" />.</param>
public sealed record ModListsLoadResult(ModListsDocument Document, ModListsLoadStatus Status, string? Problem);