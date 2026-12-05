using System.Diagnostics;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// One published Linux QMM started with its own <c>--app-data</c> folder and <c>HOME</c>, for the flows that drive it
/// over AT-SPI2 (the Linux twin of <see cref="QmmSession" />). It limits the given accessibility bus connection to this
/// QMM's application. Disposing kills QMM; the bus connection stays the caller's.
/// </summary>
public sealed class LinuxQmmSession : IDisposable
{
    private readonly Process _process;

    /// <summary>
    /// Starts QMM.
    /// </summary>
    /// <param name="desktop">The accessibility bus; its searches are limited to this QMM from now on.</param>
    /// <param name="appPath">The published QMM.</param>
    /// <param name="appDataFolder">Passed as <c>--app-data</c>.</param>
    /// <param name="home">Passed as <c>HOME</c>, with <c>XDG_CONFIG_HOME</c> and <c>XDG_DATA_HOME</c> removed, so
    /// Heroic detection and the trash use it.</param>
    public LinuxQmmSession(AtSpiDesktop desktop, string appPath, string appDataFolder, string home)
    {
        ArgumentNullException.ThrowIfNull(desktop);

        var start = new ProcessStartInfo(appPath) { ArgumentList = { "--app-data", appDataFolder } };
        start.Environment["HOME"] = home;
        start.Environment.Remove("XDG_CONFIG_HOME");
        start.Environment.Remove("XDG_DATA_HOME");
        _process = Process.Start(start) ?? throw new InvalidOperationException($"{appPath} didn't start.");
        desktop.ProcessId = _process.Id;
    }

    /// <summary>
    /// Whether QMM has exited.
    /// </summary>
    public bool HasExited => _process.HasExited;

    public void Dispose()
    {
        if (!_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            _process.WaitForExit(TimeSpan.FromSeconds(10));
        }

        _process.Dispose();
    }
}