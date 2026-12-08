using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Services;

namespace QMM.Tests.Unit.Logging.WhenStartingNewLogFile;

public class ForNewLogFileStarter
{
    private static readonly string OldFile = Path.Combine(Path.GetTempPath(), "logs", "qmm-20261208T100000Z.log");
    private static readonly string NewFile = Path.Combine(Path.GetTempPath(), "logs", "qmm-20261208T110000Z.log");

    private readonly ILogFileSwitcher _switcher = Substitute.For<ILogFileSwitcher>();
    private readonly IStartupLogWriter _writer = Substitute.For<IStartupLogWriter>();
    private readonly FakeLogger<NewLogFileStarter> _logger = new();

    private Task StartAsync() => new NewLogFileStarter(_switcher, _writer, _logger).StartAsync();

    [Test]
    public async Task WritesTheFirstEntriesIntoTheNewFile()
    {
        _switcher.CurrentFilePath.Returns(OldFile);
        _switcher.SwitchToNewFile().Returns(NewFile);

        await StartAsync();

        Received.InOrder(() =>
        {
            _switcher.SwitchToNewFile();
            _writer.Write();
        });
        var messages = _logger.Collector.GetSnapshot().Select(record => record.Message).ToList();
        await Assert.That(messages).IsEquivalentTo([
            "Cleared the log view; continuing in a new log file",
            $"Continued from {OldFile} into {NewFile}",
        ]);
    }

    [Test]
    public async Task DoesNothingButSayItWithoutALogFile()
    {
        _switcher.CurrentFilePath.Returns((string?)null);

        await StartAsync();

        _switcher.DidNotReceive().SwitchToNewFile();
        _writer.DidNotReceive().Write();
        await Assert.That(_logger.LatestRecord.Message).IsEqualTo("Cleared the log view; this run has no log file");
    }

    [Test]
    public async Task KeepsTheOldFileWhenTheNewOneCantBeOpened()
    {
        _switcher.CurrentFilePath.Returns(OldFile);
        _switcher.SwitchToNewFile().Throws(new IOException("disk full"));

        await StartAsync();

        _writer.DidNotReceive().Write();
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(_logger.LatestRecord.Message)
            .IsEqualTo($"Couldn't start a new log file; logging continues in {OldFile}");
        await Assert.That(_logger.LatestRecord.Exception).IsTypeOf<IOException>();
    }
}