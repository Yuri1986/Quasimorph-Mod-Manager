using Microsoft.Extensions.Logging;

using NSubstitute;

namespace QMM.Tests.Unit.Logging.WhenExceptionIsUnhandled;

public class ForProcess : UnhandledExceptionTestBase
{
    [Test]
    public async Task TerminatingCrash_IsCriticalAndFlushedAfterLogging()
    {
        var levelAtFlush = (LogLevel?)null;
        Flusher.When(f => f.FlushAndClose()).Do(_ => levelAtFlush = Logger.LatestRecord.Level);

        Handler.LogProcessException(Exception, isTerminating: true);

        await Assert.That(levelAtFlush).IsEqualTo(LogLevel.Critical);
        await Assert.That(Logger.LatestRecord.Exception).IsSameReferenceAs(Exception);
    }

    [Test]
    public async Task NonTerminatingException_IsAnErrorWithoutFlush()
    {
        Handler.LogProcessException(Exception, isTerminating: false);

        await Assert.That(Logger.LatestRecord.Level).IsEqualTo(LogLevel.Error);
        Flusher.DidNotReceive().FlushAndClose();
    }
}