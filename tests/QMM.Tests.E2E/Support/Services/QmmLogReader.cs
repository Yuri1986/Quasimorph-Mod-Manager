namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Reads the end of QMM's newest log file in an <c>&lt;AppData&gt;</c> folder, for failure messages: CI keeps the test
/// output, and QMM's log usually says why a step didn't happen.
/// </summary>
public sealed class QmmLogReader
{
    private readonly string? _appDataFolder;

    private const int LineCount = 30;

    public QmmLogReader(string? appDataFolder)
    {
        _appDataFolder = appDataFolder;
    }

    /// <summary>
    /// The last lines of the newest log in the app data folder's <c>logs</c>, after the settings dump, or an empty string
    /// when there is none.
    /// </summary>
    public string Tail()
    {
        var logs = _appDataFolder is null ? null : new DirectoryInfo(Path.Combine(_appDataFolder, "logs"));
        if (logs is not { Exists: true }
            || logs.GetFiles("*.log").OrderByDescending(file => file.LastWriteTimeUtc).FirstOrDefault() is not { } newest)
        {
            return string.Empty;
        }

        try
        {
            using var stream = new FileStream(newest.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            var lines = reader.ReadToEnd()
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(line => !line.Contains("StartupLogWriter", StringComparison.Ordinal));
            return $"{Environment.NewLine}QMM log ({newest.Name}), last lines after the settings:{Environment.NewLine}"
                + string.Join(Environment.NewLine, lines.TakeLast(LineCount));
        }
        catch (IOException exception)
        {
            return $" (QMM log unreadable: {exception.Message})";
        }
    }
}