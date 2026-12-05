using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Support.Abstractions;

/// <summary>
/// What a shared scenario needs from the machine it runs on, apart from driving the window: a fake game install laid
/// out the way this operating system has it (on Linux inside a Wine prefix), a fake game process that QMM's guard
/// sees, and a look into the system trash. Made by <see cref="TestMachineFactory" />. Disposing stops QMM and the fake
/// game and deletes what was made.
/// </summary>
public interface ITestMachine : IDisposable
{
    /// <summary>
    /// The fake game install, its <c>&lt;AppData&gt;</c> folder and its game data folder.
    /// </summary>
    FakeGameInstall Game { get; }

    /// <summary>
    /// The game data folder QMM should detect on its own, where the game keeps <c>modprefs.json</c> on this system.
    /// </summary>
    string DetectedGameDataFolder { get; }

    /// <summary>
    /// Starts QMM like <see cref="StartQmmAsync" />, but with no network: its HTTP(S) proxy is a closed port of this
    /// machine, so every Steam, GitHub and SteamCMD request fails at once, as it does offline.
    /// </summary>
    Task<IQmmDriver> StartQmmWithoutNetworkAsync(params string[] arguments);

    /// <summary>
    /// Puts the fake game's executable in the game folder and returns a Launch command (the setting) that starts it the
    /// way this system would: directly on Windows, under Wine on Linux.
    /// </summary>
    string PrepareGameLaunchCommand();

    /// <summary>
    /// Waits until the fake game runs, for example after QMM's Launch game.
    /// </summary>
    /// <exception cref="TimeoutException">When it doesn't run within <paramref name="timeout" />.</exception>
    Task WaitForGameAsync(TimeSpan timeout);

    /// <summary>
    /// Starts the published QMM with <c>--app-data</c> set to the fake install's app data folder and waits for its
    /// window.
    /// </summary>
    /// <param name="arguments">More command-line arguments, for example <c>--LogLevel=Debug</c>.</param>
    Task<IQmmDriver> StartQmmAsync(params string[] arguments);

    /// <summary>
    /// Starts a fake <c>Quasimorph.exe</c> from the game folder, natively on Windows and under Wine on Linux, and waits
    /// until it runs.
    /// </summary>
    Task StartGameAsync();

    /// <summary>
    /// Ends the fake game and waits until QMM's guard can no longer see it.
    /// </summary>
    Task StopGameAsync();

    /// <summary>
    /// Whether the system trash (the Recycle Bin on Windows, the freedesktop trash in the home folder on Linux) holds
    /// a folder that was at <paramref name="originalPath" />.
    /// </summary>
    bool TrashHolds(string originalPath);
}