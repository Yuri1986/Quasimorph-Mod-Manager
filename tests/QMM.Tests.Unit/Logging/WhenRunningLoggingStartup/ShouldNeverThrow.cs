using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;

namespace QMM.Tests.Unit.Logging.WhenRunningLoggingStartup;

public class ShouldNeverThrow : LoggingTestBase
{
    private readonly IStartupLogWriter _writer = Substitute.For<IStartupLogWriter>();
    private readonly ILogRetentionCleaner _cleaner = Substitute.For<ILogRetentionCleaner>();
    private readonly ILogSession _session = Substitute.For<ILogSession>();
    private readonly FakeLogger<LoggingStartup> _logger = new();

    private void Run() => new LoggingStartup(_writer, _cleaner, _session, SettingsMonitor, _logger).Run();

    [Test]
    public async Task AndCleanTheRunsFolderAfterTheFirstEntries()
    {
        _session.Target.Returns(new LogTarget(AppDataLogs, LogTargetStatus.Configured, null));
        _session.StartedAt.Returns(Clock.UtcNow);

        Run();

        Received.InOrder(() =>
        {
            _writer.Write();
            _cleaner.Clean(AppDataLogs, Clock.UtcNow, 14);
        });
        await Assert.That(_logger.Collector.Count).IsEqualTo(0);
    }

    [Test]
    public async Task AndSkipCleanupWithoutALogFolder()
    {
        _session.Target.Returns(new LogTarget(null, LogTargetStatus.None, "no log file"));

        Run();

        _cleaner.DidNotReceiveWithAnyArgs().Clean(default!, default, default);
        await Assert.That(_logger.Collector.Count).IsEqualTo(0);
    }

    [Test]
    public async Task WhenAStepFails()
    {
        _writer.When(w => w.Write()).Throw(new InvalidOperationException("boom"));

        Run();

        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Error);
    }
}