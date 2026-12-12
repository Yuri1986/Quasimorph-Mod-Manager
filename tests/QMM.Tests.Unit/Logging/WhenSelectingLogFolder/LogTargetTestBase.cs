using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;
using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.Logging.WhenSelectingLogFolder;

public abstract class LogTargetTestBase : LoggingTestBase
{
    protected LogTarget Select(string? configured) => new LogTargetSelector(FileSystem, Paths, Probe, new PathContainment(FileSystem, Location)).Select(configured);
}