using System.Globalization;
using System.IO.Abstractions;
using System.Text;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Time.Abstractions;

using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace QMM.Platform.Shared.Logging.Services;

/// <summary>
/// Serilog sink for this run's log file: starts in <see cref="ILogSession.FilePath" />, continues in <c>_001</c>,
/// <c>_002</c>, ... at the size limit, and moves to a new file named by the current time on
/// <see cref="SwitchToNewFile" />. Writes nothing when the run has no log file. Register it as a singleton (it holds the
/// open file); the logger and the container may both dispose it.
/// </summary>
public sealed class LogFileSink : ILogEventSink, ILogFileSwitcher, IDisposable
{
    private readonly ILogSession _session;
    private readonly IClock _clock;
    private readonly ILogFileNaming _naming;
    private readonly IFileSystem _fileSystem;
    private readonly Lock _lock = new();
    private Logger? _file;
    private string? _path;
    private bool _disposed;

    public LogFileSink(ILogSession session, IClock clock, ILogFileNaming naming, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(naming);
        ArgumentNullException.ThrowIfNull(fileSystem);
        _session = session;
        _clock = clock;
        _naming = naming;
        _fileSystem = fileSystem;
        if (session.FilePath is { } path)
        {
            _path = path;
            _file = CreateFileLogger(path);
        }
    }

    /// <inheritdoc />
    public string? CurrentFilePath
    {
        get
        {
            lock (_lock)
            {
                return _path;
            }
        }
    }

    /// <inheritdoc />
    public void Emit(LogEvent logEvent)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        lock (_lock)
        {
            _file?.Write(logEvent);
        }
    }

    /// <inheritdoc />
    public string? SwitchToNewFile()
    {
        lock (_lock)
        {
            if (_disposed || _path is null || _session.Target.Folder is not { } folder)
            {
                return null;
            }

            var path = _fileSystem.Path.Combine(folder, _naming.FileName(_clock.UtcNow));

            // Serilog reports a file it can't open only to its self-log, so open it once here: a failure keeps the
            // old file and reaches the caller.
            _fileSystem.Directory.CreateDirectory(folder);
            using (_fileSystem.File.Open(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite))
            {
            }

            var next = CreateFileLogger(path);
            _file?.Dispose();
            _file = next;
            _path = path;
            return path;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _file?.Dispose();
            _file = null;
        }
    }

    private Logger CreateFileLogger(string path) =>
        new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .WriteTo.File(
                path,
                formatProvider: CultureInfo.InvariantCulture,
                outputTemplate: SerilogLoggerBuilder.OutputTemplate,
                fileSizeLimitBytes: _session.FileSizeLimitBytes,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: null,
                encoding: new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
            .CreateLogger();
}