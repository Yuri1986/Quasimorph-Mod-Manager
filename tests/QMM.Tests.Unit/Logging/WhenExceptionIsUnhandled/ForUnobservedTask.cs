using Microsoft.Extensions.Logging;

using NSubstitute;

namespace QMM.Tests.Unit.Logging.WhenExceptionIsUnhandled;

public class ForUnobservedTask : UnhandledExceptionTestBase
{
    [Test]
    public async Task ItIsAnErrorWithoutFlush()
    {
        Handler.LogUnobservedTaskException(Exception);

        await Assert.That(Logger.LatestRecord.Level).IsEqualTo(LogLevel.Error);
        Flusher.DidNotReceive().FlushAndClose();
    }
}