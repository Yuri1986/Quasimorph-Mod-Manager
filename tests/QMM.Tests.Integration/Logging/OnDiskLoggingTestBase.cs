using Microsoft.Extensions.Logging;

using NSubstitute;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;
using QMM.Platform.Shared.Logging.Services;

using Serilog.Core;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace QMM.Tests.Integration.Logging;

/// <summary>
/// A real temp folder for log files, deleted after each test.
/// </summary>
public abstract class OnDiskLoggingTestBase : IDisposable
{
    protected static readonly DateTimeOffset Start = new(2026, 11, 29, 16, 30, 5, TimeSpan.Zero);

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("qmm-it-logging-");

    protected string TempRoot => _root.FullName;

    protected string LogFolder => Path.Combine(TempRoot, "logs");

    /// <summary>
    /// Runs <paramref name="write" /> against a Serilog-backed <see cref="ILogger" /> that logs to
    /// <see cref="LogFolder" /> like the app does, then closes the file.
    /// </summary>
    protected void WriteLog(long fileSizeLimitBytes, Action<ILogger> write)
    {
        Directory.CreateDirectory(LogFolder);
        var session = Substitute.For<ILogSession>();
        session.StartedAt.Returns(Start);
        session.Target.Returns(new LogTarget(LogFolder, LogTargetStatus.Configured, null));
        session.FilePath.Returns(Path.Combine(LogFolder, new LogFileNaming().FileName(Start)));
        session.FileSizeLimitBytes.Returns(fileSizeLimitBytes);

        var builder = new SerilogLoggerBuilder(new LoggingLevelSwitch(LogEventLevel.Debug), [new LogFileSink(session)]);
        using var provider = new SerilogLoggerProvider(builder.Build(), dispose: true);
        write(provider.CreateLogger("QMM.Tests.Category"));
    }

    protected string[] LogFileNames() =>
        [.. Directory.GetFiles(LogFolder).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal)];

    public void Dispose()
    {
        _root.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }
}