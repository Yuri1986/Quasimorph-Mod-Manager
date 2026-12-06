namespace QMM.Core.Installation.Models;

/// <summary>
/// A mod or queued item that couldn't be downloaded, installed or updated: by the download queue (it stays in the
/// queue as Failed) or by an update run (it keeps its old version).
/// </summary>
/// <param name="Title">The mod's or item's title.</param>
/// <param name="Error">Why it failed.</param>
public sealed record InstallFailure(string Title, string Error);