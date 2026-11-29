using Microsoft.Extensions.Logging;

namespace QMM.Tests.Integration.Logging.WhenWritingLogFiles;

public class ForSizeLimit : OnDiskLoggingTestBase
{
    [Test]
    public async Task LoggingContinuesInNumberedFiles()
    {
        WriteLog(300, logger =>
        {
            for (var i = 0; i < 20; i++)
            {
                logger.LogInformation("An entry with enough text to fill the small size limit quickly");
            }
        });

        var names = LogFileNames();

        await Assert.That(names[0]).IsEqualTo("qmm-20261129T163005Z.log");
        await Assert.That(names[1]).IsEqualTo("qmm-20261129T163005Z_001.log");
        await Assert.That(names.Length).IsGreaterThanOrEqualTo(3);
        await Assert.That(names[2]).IsEqualTo("qmm-20261129T163005Z_002.log");
    }
}