using System.Text.RegularExpressions;

using Microsoft.Extensions.Logging;

namespace QMM.Tests.Integration.Logging.WhenWritingLogFiles;

public partial class ShouldNameTheFileByStartTime : OnDiskLoggingTestBase
{
    [Test]
    public async Task InOneFile()
    {
        WriteLog(10 * 1024 * 1024, logger => logger.LogInformation("Installed MCM"));

        await Assert.That(LogFileNames()).IsEquivalentTo(["qmm-20261129T163005Z.log"]);
    }

    [Test]
    public async Task WithTimestampLevelCategoryMessageAndException()
    {
        WriteLog(10 * 1024 * 1024, logger =>
        {
            logger.LogInformation("Installed MCM");
            logger.LogError(new InvalidOperationException("boom"), "Install failed");
        });

        var lines = await File.ReadAllLinesAsync(Path.Combine(LogFolder, "qmm-20261129T163005Z.log"));

        await Assert.That(EntryPattern().IsMatch(lines[0])).IsTrue();
        await Assert.That(lines[0]).EndsWith(" [INF] QMM.Tests.Category: Installed MCM");
        await Assert.That(lines[1]).EndsWith(" [ERR] QMM.Tests.Category: Install failed");
        await Assert.That(lines[2]).StartsWith("System.InvalidOperationException: boom");
    }

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}[+-]\d{2}:\d{2} \[INF\] ")]
    private static partial Regex EntryPattern();
}