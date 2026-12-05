using Microsoft.Extensions.Logging;

using QMM.App.Shell.ViewModels;
using QMM.Core.Logging.Models;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell;

public abstract class LogPaneTestBase
{
    protected MainWindowViewModelBuilder Builder { get; } = new();

    protected static LogFeedEntry Entry(string message, LogLevel level = LogLevel.Information) =>
        new(DateTimeOffset.UnixEpoch, level, "Test", message, null);

    protected LogPaneViewModel Pane() => Builder.BuildLogPane();
}