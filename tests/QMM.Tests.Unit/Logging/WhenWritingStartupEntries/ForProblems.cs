using Microsoft.Extensions.Logging;

using NSubstitute;

using QMM.Core.Logging.Models;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Logging.WhenWritingStartupEntries;

public class ForProblems : StartupLogTestBase
{
    [Test]
    public async Task LogFolderFallback_IsAWarning()
    {
        Session.Target.Returns(new LogTarget(AppDataLogs, LogTargetStatus.Fallback, "Log folder x can't be written"));

        Write();

        await Assert.That(Logger.Collector.GetSnapshot())
            .Contains(r => r.Level == LogLevel.Warning && r.Message == "Log folder x can't be written");
    }

    [Test]
    public async Task UnusableSettingsFile_IsAWarning()
    {
        SettingsFile.LastResult.Returns(new SettingsFileReadResult(new SettingsFile(), SettingsFileStatus.Corrupt, "settings.json is corrupt"));

        Write();

        await Assert.That(Logger.Collector.GetSnapshot())
            .Contains(r => r.Level == LogLevel.Warning && r.Message == "settings.json is corrupt");
    }

    [Test]
    public async Task RejectedOverride_IsAWarning()
    {
        RejectedOverrides.Report(["Ignored the argument --LogRetentionDays: \"abc\" isn't a valid value for LogRetentionDays."]);

        Write();

        await Assert.That(Logger.Collector.GetSnapshot())
            .Contains(r => r.Level == LogLevel.Warning && r.Message.StartsWith("Ignored the argument --LogRetentionDays", StringComparison.Ordinal));
    }
}