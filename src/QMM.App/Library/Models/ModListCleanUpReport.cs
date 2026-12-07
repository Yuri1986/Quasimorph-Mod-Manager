namespace QMM.App.Library.Models;

/// <summary>
/// What Clean up mod list did, shown once the clean-up has finished and no longer counts as running.
/// </summary>
/// <param name="IsError">Whether nothing was cleaned up because of a problem (shown as an error).</param>
/// <param name="Message">The text to show.</param>
public sealed record ModListCleanUpReport(bool IsError, string Message);