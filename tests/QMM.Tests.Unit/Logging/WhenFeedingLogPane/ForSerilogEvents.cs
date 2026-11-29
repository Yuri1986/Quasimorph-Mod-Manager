using Microsoft.Extensions.Logging;

using QMM.Core.Logging.Services;
using QMM.Platform.Shared.Logging.Services;

using Serilog.Events;
using Serilog.Parsing;

namespace QMM.Tests.Unit.Logging.WhenFeedingLogPane;

public class ForSerilogEvents
{
    [Test]
    public async Task LevelCategoryMessageAndException_AreKept()
    {
        var feed = new LogFeed();
        var exception = new InvalidOperationException("boom");
        var template = new MessageTemplateParser().Parse("Installed {ModFolder}");
        var logEvent = new LogEvent(
            DateTimeOffset.UnixEpoch,
            LogEventLevel.Fatal,
            exception,
            template,
            [
                new LogEventProperty("ModFolder", new ScalarValue("MCM")),
                new LogEventProperty("SourceContext", new ScalarValue("QMM.Test")),
            ]);

        new LogFeedSink(feed).Emit(logEvent);

        var entry = feed.GetRecent().Single();
        await Assert.That(entry.Level).IsEqualTo(LogLevel.Critical);
        await Assert.That(entry.Category).IsEqualTo("QMM.Test");
        await Assert.That(entry.Message).IsEqualTo("Installed \"MCM\"");
        await Assert.That(entry.Exception).Contains("boom");
    }
}