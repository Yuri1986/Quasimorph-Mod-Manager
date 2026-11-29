using Microsoft.Extensions.Logging;

using NSubstitute;

namespace QMM.Tests.Unit.Logging.WhenExceptionIsUnhandled;

public class ForUiThread : UnhandledExceptionTestBase
{
    [Test]
    public async Task ItIsLoggedAsCritical()
    {
        Handler.LogUiThreadException(Exception);

        await Assert.That(Logger.LatestRecord.Level).IsEqualTo(LogLevel.Critical);
        await Assert.That(Logger.LatestRecord.Exception).IsSameReferenceAs(Exception);
    }

    [Test]
    public async Task TheFollowingCrashIsNotLoggedTwiceButFlushed()
    {
        Handler.LogUiThreadException(Exception);

        Handler.LogProcessException(Exception, isTerminating: true);

        await Assert.That(Logger.Collector.Count).IsEqualTo(1);
        Flusher.Received(1).FlushAndClose();
    }
}