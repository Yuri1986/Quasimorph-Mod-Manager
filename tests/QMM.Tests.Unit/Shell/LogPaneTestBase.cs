using Microsoft.Extensions.Logging;

using QMM.Core.Logging.Models;

namespace QMM.Tests.Unit.Shell;

public abstract class LogPaneTestBase
{
    protected static LogFeedEntry Entry(string message, LogLevel level = LogLevel.Information) =>
        new(DateTimeOffset.UnixEpoch, level, "Test", message, null);
}