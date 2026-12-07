using Microsoft.Extensions.Options;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Logging;

/// <summary>
/// An in-memory file system with an <c>&lt;AppData&gt;</c> folder, a fixed clock and substitute settings.
/// </summary>
public abstract class LoggingTestBase
{
    protected LoggingTestBase()
    {
        Root = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-logging");
        AppDataLogs = FileSystem.Path.Combine(Root, "app-data", "logs");
        Paths.LogsFolder.Returns(AppDataLogs);
        Probe.CanWrite(Arg.Any<string>()).Returns(true);
        SettingsMonitor.CurrentValue.Returns(_ => Settings);
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected FakeClock Clock { get; } = new();

    protected string Root { get; }

    protected string AppDataLogs { get; }

    protected IAppDataPaths Paths { get; } = Substitute.For<IAppDataPaths>();

    protected IWriteAccessProbe Probe { get; } = Substitute.For<IWriteAccessProbe>();

    /// <summary>
    /// How folder paths are compared (ordinal, like Linux, unless a test says otherwise).
    /// </summary>
    protected FixedAppDataLocation Location { get; set; } = new(Path.GetTempPath());

    protected QmmSettings Settings { get; set; } = new()
    {
        LogFileSizeLimitBytes = 1024 * 1024,
        LogRetentionDays = 14,
        LogLevel = LogLevelSetting.Information,
        GameProcessNames = ["Quasimorph.exe", "Quasimorph"],
    };

    protected IOptionsMonitor<QmmSettings> SettingsMonitor { get; } = Substitute.For<IOptionsMonitor<QmmSettings>>();

    protected string PathUnderRoot(params string[] parts) => FileSystem.Path.Combine([Root, .. parts]);
}