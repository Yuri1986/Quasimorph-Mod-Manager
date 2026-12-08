using Microsoft.Extensions.Logging;

namespace QMM.Tests.Integration.Logging.WhenStartingNewLogFile;

/// <summary>
/// The log pane's Clear (#143) on a real file system, on Windows and Linux alike.
/// </summary>
public class ShouldKeepTheOldFile : OnDiskLoggingTestBase
{
    [Test]
    public async Task AndWriteLaterEntriesToANewFileNamedByTheCurrentTime()
    {
        string? switched = null;
        string? current = null;
        WriteLog(10 * 1024 * 1024, (logger, switcher) =>
        {
            logger.LogInformation("Before clear");
            Clock.Advance(TimeSpan.FromMinutes(5));
            switched = switcher.SwitchToNewFile();
            current = switcher.CurrentFilePath;
            logger.LogInformation("After clear");
        });

        var newFile = Path.Combine(LogFolder, "qmm-20261129T163505Z.log");
        await Assert.That(LogFileNames()).IsEquivalentTo(["qmm-20261129T163005Z.log", "qmm-20261129T163505Z.log"]);
        await Assert.That(switched).IsEqualTo(newFile);
        await Assert.That(current).IsEqualTo(newFile);
        var oldLines = await File.ReadAllLinesAsync(Path.Combine(LogFolder, "qmm-20261129T163005Z.log"));
        var newLines = await File.ReadAllLinesAsync(newFile);
        await Assert.That(oldLines.Single()).EndsWith("Before clear");
        await Assert.That(newLines.Single()).EndsWith("After clear");
    }

    [Test]
    public async Task AndApplyTheSizeLimitToTheNewFile()
    {
        WriteLog(1024, (logger, switcher) =>
        {
            Clock.Advance(TimeSpan.FromSeconds(1));
            switcher.SwitchToNewFile();
            for (var i = 0; i < 40; i++)
            {
                logger.LogInformation("An entry with some padding to fill the file quickly");
            }
        });

        await Assert.That(LogFileNames()).Contains("qmm-20261129T163006Z_001.log");
    }

    [Test]
    public async Task AndKeepLoggingToTheOldFileWhenTheNewOneCantBeOpened()
    {
        Exception? failure = null;
        string? current = null;
        WriteLog(10 * 1024 * 1024, (logger, switcher) =>
        {
            Clock.Advance(TimeSpan.FromSeconds(1));

            // A folder where the new file should go makes opening it fail on every OS.
            Directory.CreateDirectory(Path.Combine(LogFolder, "qmm-20261129T163006Z.log"));
            failure = Record(() => switcher.SwitchToNewFile());
            current = switcher.CurrentFilePath;
            logger.LogInformation("Still logging");
        });

        await Assert.That(failure is IOException or UnauthorizedAccessException).IsTrue();
        await Assert.That(current).IsEqualTo(Path.Combine(LogFolder, "qmm-20261129T163005Z.log"));
        var lines = await File.ReadAllLinesAsync(Path.Combine(LogFolder, "qmm-20261129T163005Z.log"));
        await Assert.That(lines.Single()).EndsWith("Still logging");
    }

    private static Exception? Record(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return exception;
        }
    }
}