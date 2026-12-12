using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Abstractions;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Packaging;

/// <summary>
/// The installed copy's side of the self-update flow: a fake game install, <c>settings.json</c> in the copy's default
/// <c>&lt;AppData&gt;</c> with a non-default value (<c>logLevel</c> Debug) that must survive the update, and the log
/// line QMM writes after Velopack restarts it. The default <c>&lt;AppData&gt;</c> is used, not <c>--app-data</c>,
/// because Velopack restarts QMM without the original arguments.
/// </summary>
public abstract class PackageUpdateTestBase : IDisposable
{
    protected static readonly TimeSpan UpdateTimeout = TimeSpan.FromMinutes(3);

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    protected PackageUpdateTestBase()
    {
        Settings = new PackageTestSettingsReader(new SystemEnvironment()).Read();
        Directory.CreateDirectory(Settings.AppDataFolder);
        Game.WriteSettings(withSteamCmdStub: true);
        var settings = Game.ReadSettings()!;
        settings["checkQmmUpdatesOnStartup"] = true;
        settings["logLevel"] = "Debug";
        File.WriteAllText(SettingsFile, settings.ToJsonString(Indented));
    }

    protected PackageTestSettings Settings { get; }

    protected FakeGameInstall Game { get; } = new();

    protected string SettingsFile => Path.Combine(Settings.AppDataFolder, "settings.json");

    /// <summary>
    /// Starts the installed copy with <c>--update-feed</c> and its default <c>&lt;AppData&gt;</c>, driven through Appium
    /// on Windows and AT-SPI on Linux.
    /// </summary>
    protected async Task<IQmmDriver> StartInstalledCopyAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            var session = new QmmSession(new E2ESettingsReader(new SystemEnvironment()).Read(), ["--update-feed", Settings.FeedFolder]);
            return new AppiumQmmDriver(session, Settings.AppDataFolder);
        }

        var desktop = await new AtSpiConnector(new SystemEnvironment()).ConnectAsync();
        var appImage = Process.Start(new ProcessStartInfo(Settings.AppPath) { ArgumentList = { "--update-feed", Settings.FeedFolder } })!;
        return new AtSpiQmmDriver(desktop, appImage, Settings.AppDataFolder);
    }

    /// <summary>
    /// Waits for a log file in <c>&lt;AppData&gt;/logs</c> that says QMM restarted as <paramref name="version" />.
    /// </summary>
    protected async Task<bool> WaitForRestartLogAsync(string version)
    {
        var line = $"QMM restarted after updating to {version}";
        var logs = Path.Combine(Settings.AppDataFolder, "logs");
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < UpdateTimeout)
        {
            if (Directory.Exists(logs) && Directory.EnumerateFiles(logs, "*.log").Any(file => ReadShared(file).Contains(line, StringComparison.Ordinal)))
            {
                return true;
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        return false;
    }

    /// <summary>
    /// Whether any log file in <c>&lt;AppData&gt;/logs</c> has a line containing <paramref name="text" /> now.
    /// </summary>
    protected bool LogContains(string text)
    {
        var logs = Path.Combine(Settings.AppDataFolder, "logs");
        return Directory.Exists(logs) && Directory.EnumerateFiles(logs, "*.log").Any(file => ReadShared(file).Contains(text, StringComparison.Ordinal));
    }

    /// <summary>
    /// Turns the startup mod update check on, with one manual mod (no source to ask, so it needs no network), so its
    /// log line shows that startup went on past the QMM update prompt.
    /// </summary>
    protected void TurnOnModUpdateCheck()
    {
        Game.AddMod("E2E Manual", "QMM_E2E_Manual");
        var settings = JsonNode.Parse(ReadShared(SettingsFile))!.AsObject();
        settings["checkModUpdatesOnStartup"] = true;
        File.WriteAllText(SettingsFile, settings.ToJsonString(Indented));
    }

    /// <summary>
    /// The <c>logLevel</c> value in <c>settings.json</c> now.
    /// </summary>
    protected string? StoredLogLevel() =>
        JsonNode.Parse(ReadShared(SettingsFile))?["logLevel"]?.GetValue<string>();

    public void Dispose()
    {
        // The restarted copy isn't a process the test started; end every QMM so the job's next steps start clean.
        foreach (var name in new[] { "QMM", "QMM.AppImage" })
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    try
                    {
                        process.Kill(entireProcessTree: true);
                        process.WaitForExit(TimeSpan.FromSeconds(10));
                    }
                    catch (InvalidOperationException)
                    {
                        // Already gone.
                    }
                }
            }
        }

        Game.Dispose();
        GC.SuppressFinalize(this);
    }

    // Serilog keeps the current log file open; QMM may rewrite settings.json at any moment.
    private static string ReadShared(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (IOException)
        {
            return string.Empty;
        }
    }
}