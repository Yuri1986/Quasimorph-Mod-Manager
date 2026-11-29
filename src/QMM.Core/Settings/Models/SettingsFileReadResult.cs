namespace QMM.Core.Settings.Models;

/// <summary>
/// The result of reading <c>settings.json</c>.
/// </summary>
/// <param name="Content">The file's settings; empty unless <paramref name="Status" /> is <see cref="SettingsFileStatus.Loaded" />.</param>
/// <param name="Status">What happened.</param>
/// <param name="Problem">A message for the user when the file couldn't be used, otherwise <see langword="null" />.</param>
public sealed record SettingsFileReadResult(SettingsFile Content, SettingsFileStatus Status, string? Problem);