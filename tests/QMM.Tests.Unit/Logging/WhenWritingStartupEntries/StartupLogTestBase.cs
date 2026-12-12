using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.Host.Abstractions;
using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Logging.Services;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Services;
using QMM.Core.Versioning.Abstractions;

namespace QMM.Tests.Unit.Logging.WhenWritingStartupEntries;

public abstract class StartupLogTestBase : LoggingTestBase
{
    protected StartupLogTestBase()
    {
        Version.InformationalVersion.Returns("1.2.3");
        Runtime.OSDescription.Returns("TestOS 1.0");
        Runtime.RuntimeIdentifier.Returns("test-x64");
        Runtime.FrameworkDescription.Returns(".NET 10.0.0");
        Session.Target.Returns(new LogTarget(AppDataLogs, LogTargetStatus.Configured, null));
    }

    protected FakeLogger<StartupLogWriter> Logger { get; } = new();

    protected IVersionProvider Version { get; } = Substitute.For<IVersionProvider>();

    protected IRuntimeInfo Runtime { get; } = Substitute.For<IRuntimeInfo>();

    protected ISettingsFileReader SettingsFile { get; } = Substitute.For<ISettingsFileReader>();

    protected RejectedSettingOverrides RejectedOverrides { get; } = new();

    protected IGitHubTokenStatus GitHubToken { get; } = Substitute.For<IGitHubTokenStatus>();

    protected ILogSession Session { get; } = Substitute.For<ILogSession>();

    protected IReadOnlyList<string> Write()
    {
        new StartupLogWriter(Logger, Version, Runtime, SettingsMonitor, SettingsFile, RejectedOverrides, GitHubToken, Session, new SettingsCatalog())
            .Write();
        return [.. Logger.Collector.GetSnapshot().Select(record => record.Message)];
    }
}