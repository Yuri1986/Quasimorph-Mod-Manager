using System.Globalization;

using Microsoft.Extensions.Logging;

using QMM.Core.Logging.Models;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// One row of the log pane.
/// </summary>
public sealed class LogEntryViewModel
{
    public LogEntryViewModel(LogFeedEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Entry = entry;
    }

    /// <summary>
    /// The entry shown.
    /// </summary>
    public LogFeedEntry Entry { get; }

    /// <summary>
    /// The local time of day it was written.
    /// </summary>
    public string Time => Entry.Timestamp.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>
    /// The level as three letters, as in the log file.
    /// </summary>
    public string Level => Entry.Level switch
    {
        LogLevel.Trace => "VRB",
        LogLevel.Debug => "DBG",
        LogLevel.Information => "INF",
        LogLevel.Warning => "WRN",
        LogLevel.Error => "ERR",
        LogLevel.Critical => "FTL",
        _ => string.Empty,
    };

    /// <summary>
    /// The rendered message.
    /// </summary>
    public string Message => Entry.Message;

    /// <summary>
    /// The exception with its stack trace, or <see langword="null" />, shown as a tooltip.
    /// </summary>
    public string? Exception => Entry.Exception;

    /// <summary>
    /// Whether the row is highlighted as a warning.
    /// </summary>
    public bool IsWarning => Entry.Level == LogLevel.Warning;

    /// <summary>
    /// Whether the row is highlighted as an error.
    /// </summary>
    public bool IsError => Entry.Level >= LogLevel.Error && Entry.Level != LogLevel.None;

    /// <summary>
    /// Whether the entry passes <paramref name="filter" />.
    /// </summary>
    public bool Matches(Models.LogFilter filter) => filter switch
    {
        Models.LogFilter.Info => Entry.Level <= LogLevel.Information,
        Models.LogFilter.Warnings => IsWarning,
        Models.LogFilter.Errors => IsError,
        _ => true,
    };

    /// <summary>
    /// The entry as plain text, as Copy and Export write it: time, level and message, then the exception's lines.
    /// </summary>
    public string Text => Exception is null ? $"{Time} {Level} {Message}" : $"{Time} {Level} {Message}{Environment.NewLine}{Exception}";
}