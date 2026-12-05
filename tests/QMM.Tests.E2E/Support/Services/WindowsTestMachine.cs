using System.Diagnostics;
using System.Runtime.Versioning;

using Microsoft.Win32;

using QMM.Core.Host.Abstractions;
using QMM.Tests.E2E.Support.Abstractions;
using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// <see cref="ITestMachine" /> on Windows: a fake install in a temp folder, QMM driven through Appium and NovaWindows,
/// the fake game as a renamed system executable that waits (<c>ping.exe</c>, so its process is named
/// <c>Quasimorph</c>), and the Recycle Bin. For <see cref="DetectableInstall.GogRegistry" /> it writes GOG's registry
/// key and makes the game data folder in <c>LocalLow</c> where QMM looks, so it changes the machine: it runs only when
/// <c>QMM_E2E_MACHINE_SETUP=1</c> (the CI job sets it) and refuses when a real Quasimorph install is there; it removes
/// both again when disposed.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsTestMachine : ITestMachine
{
    private const string GogGamesKey = @"SOFTWARE\WOW6432Node\GOG.com\Games";
    private const string GogAppName = "1429058266";
    private const string FakeGameArguments = "-n 86400 127.0.0.1";

    private readonly E2ESettings _settings;
    private readonly List<IQmmDriver> _drivers = [];
    private readonly bool _wroteRegistry;
    private readonly string? _createdDataFolder;
    private Process? _game;

    public WindowsTestMachine(DetectableInstall install, ISystemEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        _settings = new E2ESettingsReader(environment).Read();
        if (install == DetectableInstall.GogRegistry)
        {
            Skip.Unless(
                environment.GetEnvironmentVariable("QMM_E2E_MACHINE_SETUP") == "1",
                "Writes GOG's registry key and LocalLow; set QMM_E2E_MACHINE_SETUP=1 on a machine without Quasimorph (CI does).");
            var localLow = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "Magnum Scriptum LTD", "Quasimorph");
            using (var games = Registry.LocalMachine.OpenSubKey(GogGamesKey))
            {
                Skip.When(
                    games?.OpenSubKey(GogAppName) is not null || Directory.Exists(localLow),
                    "A Quasimorph install (GOG's registry key or LocalLow data) is on this machine; the scenario never touches a real one.");
            }

            Directory.CreateDirectory(localLow);
            _createdDataFolder = localLow;
            Game = new FakeGameInstall(localLow);
            using (var key = Registry.LocalMachine.CreateSubKey($@"{GogGamesKey}\{GogAppName}"))
            {
                key.SetValue("path", Game.GameFolder);
                key.SetValue("gameName", "Quasimorph");
            }

            _wroteRegistry = true;
            DetectedGameDataFolder = localLow;
        }
        else
        {
            Game = new FakeGameInstall();
            DetectedGameDataFolder = Game.GameDataFolder;
        }
    }

    public FakeGameInstall Game { get; }

    public string DetectedGameDataFolder { get; }

    public async Task<IQmmDriver> StartQmmAsync(params string[] arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        var all = new List<string> { "--app-data", Game.AppDataFolder };
        all.AddRange(arguments);
        if (_settings.WebView2Port is { } port)
        {
            all.AddRange(["--webview-debug-port", port]);
        }

        var driver = new AppiumQmmDriver(new QmmSession(_settings, all, Game.AppDataFolder), Game.AppDataFolder);
        _drivers.Add(driver);
        await driver.WaitForAsync("MainWindow", TimeSpan.FromSeconds(60));
        return driver;
    }

    public async Task<IQmmDriver> StartQmmWithoutNetworkAsync(params string[] arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        var start = new ProcessStartInfo(_settings.AppPath) { UseShellExecute = false, ArgumentList = { "--app-data", Game.AppDataFolder } };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        foreach (var (name, value) in NoNetwork.Environment)
        {
            start.Environment[name] = value;
        }

        var process = Process.Start(start) ?? throw new InvalidOperationException($"{_settings.AppPath} didn't start.");
        var stopwatch = Stopwatch.StartNew();
        while (process.MainWindowHandle == IntPtr.Zero)
        {
            if (process.HasExited || stopwatch.Elapsed > TimeSpan.FromSeconds(60))
            {
                throw new TimeoutException($"QMM's window didn't open (exited: {process.HasExited}).");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250));
            process.Refresh();
        }

        QmmSession session;
        try
        {
            session = new QmmSession(_settings, process, Game.AppDataFolder);
        }
        catch
        {
            // A QMM left running would answer the next scenario's start as its single instance.
            process.Kill(entireProcessTree: true);
            throw;
        }

        var driver = new AppiumQmmDriver(session, Game.AppDataFolder);
        _drivers.Add(driver);
        await driver.WaitForAsync("MainWindow", TimeSpan.FromSeconds(60));
        return driver;
    }

    public string PrepareGameLaunchCommand() => $"\"{CopyFakeGame()}\" {FakeGameArguments}";

    public async Task WaitForGameAsync(TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!GameIsRunning())
        {
            if (stopwatch.Elapsed > timeout)
            {
                throw new TimeoutException($"The fake game didn't run within {timeout.TotalSeconds:0} s.");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }
    }

    public async Task StartGameAsync()
    {
        var exe = CopyFakeGame();
        _game = Process.Start(new ProcessStartInfo(exe, FakeGameArguments) { UseShellExecute = false, CreateNoWindow = true })
            ?? throw new InvalidOperationException($"{exe} didn't start.");
        var stopwatch = Stopwatch.StartNew();
        while (!GameIsRunning())
        {
            if (_game.HasExited || stopwatch.Elapsed > TimeSpan.FromSeconds(30))
            {
                throw new TimeoutException($"The fake game didn't run (exited: {_game.HasExited}).");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }
    }

    public async Task StopGameAsync()
    {
        StopGame();
        var stopwatch = Stopwatch.StartNew();
        while (GameIsRunning() && stopwatch.Elapsed < TimeSpan.FromSeconds(30))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }
    }

    public bool TrashHolds(string originalPath) => new RecycleBinReader().Holds(originalPath);

    public void Dispose()
    {
        foreach (var driver in _drivers)
        {
            driver.Dispose();
        }

        StopGame();
        Game.Dispose();
        if (_wroteRegistry)
        {
            Registry.LocalMachine.DeleteSubKeyTree($@"{GogGamesKey}\{GogAppName}", throwOnMissingSubKey: false);
        }

        if (_createdDataFolder is not null && Directory.Exists(_createdDataFolder))
        {
            try
            {
                Directory.Delete(_createdDataFolder, recursive: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // QMM may still hold a backup for a moment; the runner is thrown away anyway.
            }
        }
    }

    private static bool GameIsRunning()
    {
        var processes = Process.GetProcessesByName("Quasimorph");
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return processes.Length > 0;
    }

    private string CopyFakeGame()
    {
        var exe = Path.Combine(Game.GameFolder, "Quasimorph.exe");
        File.Copy(Path.Combine(Environment.SystemDirectory, "PING.EXE"), exe, overwrite: true);
        return exe;
    }

    // Ends the fake game this machine started, and any copy QMM's Launch game started (the same executable).
    private void StopGame()
    {
        if (_game is { HasExited: false })
        {
            _game.Kill(entireProcessTree: true);
            _game.WaitForExit(TimeSpan.FromSeconds(10));
        }

        _game?.Dispose();
        _game = null;
        foreach (var process in Process.GetProcessesByName("Quasimorph"))
        {
            using (process)
            {
                try
                {
                    if (string.Equals(process.MainModule?.FileName, Path.Combine(Game.GameFolder, "Quasimorph.exe"), StringComparison.OrdinalIgnoreCase))
                    {
                        process.Kill(entireProcessTree: true);
                    }
                }
                catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // Already gone, or not ours to read.
                }
            }
        }
    }
}