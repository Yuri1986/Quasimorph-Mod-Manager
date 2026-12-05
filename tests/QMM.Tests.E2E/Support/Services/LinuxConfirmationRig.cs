using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// The setup every Linux confirmation flow shares (plan 130): a fake Heroic home with its Wine prefix, a fake game
/// install whose data folder is inside that prefix, a connection to the accessibility bus, and the published QMM
/// started against them. Call <see cref="StartAsync" /> after arranging files; dispose to stop QMM, the fake game and
/// to delete what was made.
/// </summary>
public sealed class LinuxConfirmationRig : IDisposable
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    private Process? _game;
    private AtSpiDesktop? _desktop;
    private LinuxQmmSession? _qmm;

    public LinuxConfirmationRig(HeroicLayout layout = HeroicLayout.Native)
    {
        Settings = new LinuxConfirmationSettingsReader(new SystemEnvironment()).Read();
        Heroic = new FakeHeroicHome(layout, Settings.WinePrefix);
        Game = new FakeGameInstall(Heroic.GameDataFolder);
        Heroic.InstallGame(Game.GameFolder);
    }

    public LinuxConfirmationSettings Settings { get; }

    public FakeHeroicHome Heroic { get; }

    public FakeGameInstall Game { get; }

    /// <summary>
    /// The accessibility bus, limited to the started QMM.
    /// </summary>
    public AtSpiDesktop Desktop => _desktop ?? throw new InvalidOperationException("Call StartAsync first.");

    /// <summary>
    /// Writes <c>settings.json</c> with the game folder, the game data folder in the Wine prefix and the startup
    /// update checks off, plus the SteamCMD stub when <paramref name="withSteamCmdStub" /> is set.
    /// </summary>
    public void WriteSettings(bool withSteamCmdStub)
    {
        Game.WriteSettings(withSteamCmdStub);
        var settings = Game.ReadSettings()!;
        settings["gameDataFolder"] = Heroic.GameDataFolder;
        File.WriteAllText(Game.SettingsFile, settings.ToJsonString(Indented));
    }

    /// <summary>
    /// Connects to the accessibility bus and starts QMM with the fake home.
    /// </summary>
    public async Task StartAsync()
    {
        _desktop = await new AtSpiConnector(new SystemEnvironment()).ConnectAsync();
        _qmm = new LinuxQmmSession(_desktop, Settings.AppPath, Game.AppDataFolder, Heroic.Home);
    }

    /// <summary>
    /// Waits until the library lists <paramref name="activeCount" /> active mods, so the startup scan is done and
    /// doesn't replace a row the flow selects next.
    /// </summary>
    public Task WaitForLibraryAsync(int activeCount) =>
        AtSpiDesktop.WaitUntilAsync(
            async () => (await Desktop.ReadTextAsync("Library.Active.Summary", TimeSpan.FromSeconds(60))).StartsWith($"{activeCount} loaded", StringComparison.Ordinal),
            $"the library to list {activeCount} active mods",
            TimeSpan.FromSeconds(60));

    /// <summary>
    /// Puts the mingw-built waiting executable in the game folder as <c>Quasimorph.exe</c> and starts it under Wine,
    /// with the fake Heroic's prefix, as Heroic would.
    /// </summary>
    public void StartGameUnderWine()
    {
        var exe = Path.Combine(Game.GameFolder, "Quasimorph.exe");
        File.Copy(Settings.FakeGameExe, exe, overwrite: true);
        var start = new ProcessStartInfo(Settings.Wine) { ArgumentList = { exe }, UseShellExecute = false };
        start.Environment["WINEPREFIX"] = Settings.WinePrefix;
        start.Environment["WINEDEBUG"] = "-all";
        _game = Process.Start(start) ?? throw new InvalidOperationException($"{Settings.Wine} didn't start.");
    }

    /// <summary>
    /// Waits for Wine to run the fake game (its first start in a prefix can take a while).
    /// </summary>
    /// <exception cref="TimeoutException">When it doesn't run within two minutes.</exception>
    public async Task WaitForGameAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        while (!GameRunsUnderWine())
        {
            if (_game is { HasExited: true } || stopwatch.Elapsed > TimeSpan.FromMinutes(2))
            {
                throw new TimeoutException($"Wine didn't run the fake game (exited: {_game?.HasExited}).");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500));
        }
    }

    /// <summary>
    /// Ends the fake game and the Wine server of its prefix.
    /// </summary>
    public void StopGame()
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
                if (CommandLineContains(process.Id, "Quasimorph.exe"))
                {
                    try
                    {
                        process.Kill(entireProcessTree: true);
                    }
                    catch (InvalidOperationException)
                    {
                        // Already gone.
                    }
                }
            }
        }
    }

    /// <summary>
    /// Whether the fake game, or any process whose command line names <c>Quasimorph.exe</c> (what QMM's guard looks
    /// for), runs.
    /// </summary>
    public bool GameIsRunning() =>
        _game is { HasExited: false } || Process.GetProcesses().Any(process =>
        {
            using (process)
            {
                return CommandLineContains(process.Id, "Quasimorph.exe");
            }
        });

    // Wine replaces its launcher with the game's process (same command line); a few seconds alive means Wine got past
    // starting its server and is running the exe, not failing to.
    private bool GameRunsUnderWine() =>
        _game is { HasExited: false } && DateTime.Now - _game.StartTime > TimeSpan.FromSeconds(5) && GameIsRunning();

    public void Dispose()
    {
        _qmm?.Dispose();
        StopGame();
        _desktop?.Dispose();
        Game.Dispose();
        Heroic.Dispose();
    }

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
}