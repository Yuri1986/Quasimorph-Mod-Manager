namespace QMM.Core.Logging.Models;

/// <summary>
/// The folder this run logs to.
/// </summary>
/// <param name="Folder">The existing, writable log folder, or <see langword="null" /> when there is no log file.</param>
/// <param name="Status">Whether the setting, the fallback or no folder is used.</param>
/// <param name="Problem">
/// For the status-bar note: why the setting wasn't used, or <see langword="null" /> when it was.
/// </param>
public sealed record LogTarget(string? Folder, LogTargetStatus Status, string? Problem);