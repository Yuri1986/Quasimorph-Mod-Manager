using System.Globalization;
using System.Text;

using QMM.Core.Logging.Abstractions;

using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace QMM.Platform.Shared.Logging.Services;

/// <summary>
/// Serilog sink for this run's log file: <see cref="ILogSession.FilePath" />, continued in <c>_001</c>, <c>_002</c>, ...
/// at the size limit. Writes nothing when the run has no log file. Register it as a singleton (it holds the open file);
/// the logger and the container may both dispose it.
/// </summary>
public sealed class LogFileSink : ILogEventSink, IDisposable
{
    private readonly ILogSession _session;
    private readonly Lock _lock = new();
    private Logger? _file;
    private bool _disposed;

    public LogFileSink(ILogSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        _session = session;
        if (session.FilePath is { } path)
        {
            _file = CreateFileLogger(path);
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