using System.Diagnostics;

using QMM.Core.Host.Abstractions;
using QMM.Tests.E2E.Support.Abstractions;
using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// <see cref="ITestMachine" /> on Linux, set up the way a Heroic user has it (plan 130): a fake home folder with
/// Heroic's files for the chosen layout, the game data folder inside the Wine prefix <c>wineboot</c> made, the fake
/// game (a mingw-built waiting <c>Quasimorph.exe</c>) under Wine, and the freedesktop trash in that home. QMM runs with
/// that folder as <c>HOME</c> and is driven over AT-SPI. Needs the Linux E2E job's environment (see
/// <see cref="LinuxConfirmationSettingsReader" />), an X display and an accessibility bus.
/// </summary>
public sealed class LinuxTestMachine : ITestMachine
{
    private readonly List<IQmmDriver> _drivers = [];
    private Process? _game;

    private readonly ISystemEnvironment _environment;

    public LinuxTestMachine(DetectableInstall install, ISystemEnvironment environment)
    {
        _environment = environment;
        Settings = new LinuxConfirmationSettingsReader(environment).Read();
        Heroic = new FakeHeroicHome(LayoutOf(install), Settings.WinePrefix);
        Game = new FakeGameInstall(Heroic.GameDataFolder);
        Heroic.InstallGame(Game.GameFolder);
    }

    public LinuxConfirmationSettings Settings { get; }

    /// <summary>
    /// The fake home with Heroic's files and the trash.
    /// </summary>
    public FakeHeroicHome Heroic { get; }

    public FakeGameInstall Game { get; }

    public string DetectedGameDataFolder => Heroic.GameDataFolder;

    public Task<IQmmDriver> StartQmmAsync(params string[] arguments) =>
        StartAsync(new Dictionary<string, string>(), arguments);

    public Task<IQmmDriver> StartQmmWithoutNetworkAsync(params string[] arguments) =>
        StartAsync(NoNetwork.Environment, arguments);

    private async Task<IQmmDriver> StartAsync(IReadOnlyDictionary<string, string> environment, string[] arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        var desktop = await new AtSpiConnector(_environment).ConnectAsync();
        var start = new ProcessStartInfo(Settings.AppPath) { ArgumentList = { "--app-data", Game.AppDataFolder } };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["HOME"] = Heroic.Home;
        start.Environment.Remove("XDG_CONFIG_HOME");
        start.Environment.Remove("XDG_DATA_HOME");
        foreach (var (name, value) in environment)
        {
            start.Environment[name] = value;
        }

        var process = Process.Start(start) ?? throw new InvalidOperationException($"{Settings.AppPath} didn't start.");
        desktop.ProcessId = process.Id;
        var driver = new AtSpiQmmDriver(desktop, process, Game.AppDataFolder);
        _drivers.Add(driver);
        await driver.WaitForAsync("MainWindow", TimeSpan.FromSeconds(60));
        return driver;
    }

    public string PrepareGameLaunchCommand()
    {
        var exe = CopyFakeGame();
        return $"env \"WINEPREFIX={Settings.WinePrefix}\" WINEDEBUG=-all \"{Settings.Wine}\" \"{exe}\"";
    }

    public async Task WaitForGameAsync(TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        while (!GameIsRunning())
        {
            if (stopwatch.Elapsed > timeout)
            {
                throw new TimeoutException($"The fake game didn't run under Wine within {timeout.TotalSeconds:0} s.");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500));
        }
    }

    public async Task StartGameAsync()
    {
        var exe = CopyFakeGame();
        var start = new ProcessStartInfo(Settings.Wine) { ArgumentList = { exe }, UseShellExecute = false };
        start.Environment["WINEPREFIX"] = Settings.WinePrefix;
        start.Environment["WINEDEBUG"] = "-all";
        _game = Process.Start(start) ?? throw new InvalidOperationException($"{Settings.Wine} didn't start.");

        // Wine replaces its launcher with the game's process (same command line); a few seconds alive means it got
        // past starting its server and runs the exe. The first start in a prefix can take a while.
        var stopwatch = Stopwatch.StartNew();
        while (!(_game is { HasExited: false } && DateTime.Now - _game.StartTime > TimeSpan.FromSeconds(5) && GameIsRunning()))
        {
            if (_game.HasExited || stopwatch.Elapsed > TimeSpan.FromMinutes(2))
            {
                throw new TimeoutException($"Wine didn't run the fake game (exited: {_game.HasExited}).");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500));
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

    public bool TrashHolds(string originalPath) =>
        Directory.Exists(Heroic.TrashFiles)
        && Directory.EnumerateDirectories(Heroic.TrashFiles, Path.GetFileName(originalPath) + "*").Any();

    public void Dispose()
    {
        foreach (var driver in _drivers)
        {
            driver.Dispose();
        }

        StopGame();
        Game.Dispose();
        Heroic.Dispose();
    }

    private string CopyFakeGame()
    {
        var exe = Path.Combine(Game.GameFolder, "Quasimorph.exe");
        File.Copy(Settings.FakeGameExe, exe, overwrite: true);
        return exe;
    }

    private static HeroicLayout LayoutOf(DetectableInstall install) => install switch
    {
        DetectableInstall.None or DetectableInstall.HeroicNative => HeroicLayout.Native,
        DetectableInstall.HeroicFlatpak => HeroicLayout.Flatpak,
        DetectableInstall.HeroicProton => HeroicLayout.Proton,
        _ => throw new ArgumentOutOfRangeException(nameof(install), install, "Not a Linux install."),
    };

    private static bool GameIsRunning() => Process.GetProcesses().Any(process =>
    {
        using (process)
        {
            return CommandLineContains(process.Id, "Quasimorph.exe");
        }
    });

    private static bool CommandLineContains(int processId, string text)
    {
        try
        {
            return File.ReadAllText($"/proc/{processId}/cmdline").Contains(text, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // Ends the fake game, and every process whose command line names Quasimorph.exe (what QMM's guard looks for),
    // which includes Wine's own copy of it.
    private void StopGame()
    {
        if (_game is { HasExited: false })
        {
            _game.Kill(entireProcessTree: true);
            _game.WaitForExit(TimeSpan.FromSeconds(10));
        }

        _game?.Dispose();
        _game = null;
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (process.Id != Environment.ProcessId && CommandLineContains(process.Id, "Quasimorph.exe"))
                {
                    try
                    {
                        process.Kill(entireProcessTree: true);
                    }
                    catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
                    {
                        // Already gone, or not ours.
                    }
                }
            }
        }
    }
}