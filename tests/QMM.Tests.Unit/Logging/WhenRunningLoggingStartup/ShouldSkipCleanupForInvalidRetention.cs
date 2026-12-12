using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;

namespace QMM.Tests.Unit.Logging.WhenRunningLoggingStartup;

public class ShouldSkipCleanupForInvalidRetention : LoggingTestBase
{
    private readonly IStartupLogWriter _writer = Substitute.For<IStartupLogWriter>();
    private readonly ILogRetentionCleaner _cleaner = Substitute.For<ILogRetentionCleaner>();
    private readonly ILogSession _session = Substitute.For<ILogSession>();
    private readonly FakeLogger<LoggingStartup> _logger = new();

    [Test]
    [Arguments(0)]
    [Arguments(-3)]
    [Arguments(366)]
    public async Task AndLogAWarning(int retentionDays)
    {
        Settings.LogRetentionDays = retentionDays;
        _session.Target.Returns(new LogTarget(AppDataLogs, LogTargetStatus.Configured, null));
        _session.StartedAt.Returns(Clock.UtcNow);

        new LoggingStartup(_writer, _cleaner, _session, SettingsMonitor, _logger).Run();

        _writer.Received(1).Write();
        _cleaner.DidNotReceiveWithAnyArgs().Clean(default!, default, default);
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }
}