using System.Globalization;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using QMM.Core.Http.Services;
using QMM.Core.Processes.Models;
using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Models;
using QMM.Core.SteamCmd.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Http.Services;
using QMM.Tests.Common.Processes.Services;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.SteamCmd.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;
using QMM.Tests.Unit.Support.Time.Services;

namespace QMM.Tests.Unit.SteamCmd;

/// <summary>
/// The real SteamCMD services on a fake file system, a scripted process runner and a stub HTTP handler.
/// </summary>
public abstract class SteamCmdTestBase
{
    protected SteamCmdTestBase()
    {
        Folder = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-steamcmd");
        Settings.CurrentValue = new QmmSettings
        {
            SteamCmdFolder = Folder,
            SteamCmdBusyRetries = SettingDefaultValues.SteamCmdBusyRetries,
        };
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected ScriptedProcessRunner Runner { get; } = new();

    /// <summary>
    /// The missing-library hint of <see cref="Platform" />, set like on Linux.
    /// </summary>
    protected const string Hint = "Install the 32-bit libraries.";

    // steamcmd.sh from a .tar.gz on every OS, so the tests don't depend on the host.
    protected SteamCmdPlatform Platform { get; init; } =
        new("steamcmd.sh", new Uri("https://steamcmd.invalid/steamcmd_test.tar.gz"), Hint);

    protected FakeSettingsMonitor Settings { get; } = new();

    protected RecordingExecutableFileMarker Marker { get; } = new();

    protected StubHttpMessageHandler Http { get; set; } = new();

    /// <summary>
    /// The SteamCMD folder.
    /// </summary>
    protected string Folder { get; }

    protected static SteamCmdOptions Options { get; } = new();

    /// <summary>
    /// Queues a SteamCMD run printing <paramref name="lines" /> (with <c>{folder}</c> replaced) to standard output.
    /// </summary>
    protected void EnqueueRun(int exitCode, params string[] lines) =>
        Runner.Enqueue(
            exitCode,
            [.. lines.Select(line => new ProcessOutputLine(ProcessOutputStream.StandardOutput, line.Replace("{folder}", Folder, StringComparison.Ordinal)))]);

    /// <summary>
    /// The item IDs of the run request at <paramref name="request" />, in order.
    /// </summary>
    protected List<ulong> ItemsOf(int request) =>
        [.. Runner.Requests[request].Arguments
            .Select((argument, index) => (argument, index))
            .Where(pair => pair.index > 0 && Runner.Requests[request].Arguments[pair.index - 1] == "2059170")
            .Select(pair => ulong.Parse(pair.argument, CultureInfo.InvariantCulture))];

    protected SteamCmdProcess CreateProcess() => new(
        Runner,
        FileSystem,
        Platform,
        new SteamCmdMissingLibraryDetector(),
        NullLogger<SteamCmdProcess>.Instance);

    // Starts at FakeClock.DefaultStart, the time the tests' folder write times are relative to.
    protected RecordingTimeProvider Time { get; } = new(FakeClock.DefaultStart);

    protected FakeLogger<SteamCmdClient> ClientLogger { get; } = new();

    protected SteamCmdClient CreateClient(SteamCmdOptions? options = null) => new(
        CreateProcess(),
        new SteamCmdOutputParser(),
        new SteamCmdDownloadFolderProbe(FileSystem, options ?? Options),
        new SteamCmdRunReporterFactory(new SteamCmdOutputParser()),
        Time,
        Settings,
        options ?? Options,
        ClientLogger);

    protected SteamCmdBootstrapper CreateBootstrapper() => new(
        FileSystem,
        Platform,
        new SteamCmdArchiveDownloader(
            new HttpRequestTimeout(new StubHttpClientFactory(Http), TimeProvider.System),
            new LimitedStreamCopier(FileSystem),
            FileSystem,
            Platform,
            Options,
            NullLogger<SteamCmdArchiveDownloader>.Instance),
        new SteamCmdArchiveExtractor(FileSystem, new SteamCmdArchiveReader(FileSystem), new PathContainment(FileSystem, new FixedAppDataLocation("unused"))),
        new SteamCmdArchiveVerifier(new SteamCmdArchiveReader(FileSystem)),
        Marker,
        CreateSelfUpdater(),
        NullLogger<SteamCmdBootstrapper>.Instance);

    protected SteamCmdSelfUpdater CreateSelfUpdater() => new(CreateProcess(), NullLogger<SteamCmdSelfUpdater>.Instance);

    protected SteamCmdHealthChecker CreateHealthChecker() => new(
        FileSystem,
        Platform,
        CreateSelfUpdater(),
        NullLogger<SteamCmdHealthChecker>.Instance);
}