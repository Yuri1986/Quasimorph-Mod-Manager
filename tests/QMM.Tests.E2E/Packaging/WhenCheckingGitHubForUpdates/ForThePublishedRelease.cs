using System.Diagnostics;

using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Packaging.WhenCheckingGitHubForUpdates;

/// <summary>
/// Post-release verification (plan 131): an installed copy of a published release asks the real GitHub, anonymously
/// and with no <c>--update-feed</c>, for QMM updates at startup. A copy of the previous release must be offered the
/// release just published, and a copy of that release must find itself up to date. Only QMM's log is read, not its
/// window, so older releases whose controls differ still pass. Runs in <c>post-release.yml</c> only
/// (<c>[Category("PostRelease")]</c>), against releases that exist on GitHub; Category E2E keeps it out of the default
/// test runs, and the E2E jobs leave out Category PostRelease.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ForThePublishedRelease : IDisposable
{
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromMinutes(2);

    private readonly FakeGameInstall _game = new();

    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("PostRelease")]
    public async Task OffersItOrIsUpToDate()
    {
        var settings = new PostReleaseSettingsReader(new SystemEnvironment()).Read();
        var running = await ReadVersionAsync(settings.AppPath);
        var expected = running == settings.PublishedVersion
            ? $"QMM {settings.PublishedVersion} is up to date"
            : $"QMM {settings.PublishedVersion} is available";
        _game.WriteSettings(withSteamCmdStub: true);
        _game.SetSetting("checkQmmUpdatesOnStartup", true);

        using var qmm = Process.Start(new ProcessStartInfo(settings.AppPath) { ArgumentList = { "--app-data", _game.AppDataFolder } })!;
        try
        {
            var found = await WaitForLogAsync(expected);
            await Assert.That(found).IsTrue()
                .Because($"QMM {running} should log \"{expected}\"{new QmmLogReader(_game.AppDataFolder).Tail()}");
        }
        finally
        {
            qmm.Kill(entireProcessTree: true);
            await qmm.WaitForExitAsync();
        }
    }

    public void Dispose()
    {
        _game.Dispose();
        GC.SuppressFinalize(this);
    }

    private static async Task<string> ReadVersionAsync(string app)
    {
        using var process = Process.Start(new ProcessStartInfo(app, "--version") { RedirectStandardOutput = true })!;
        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        return output.Trim();
    }

    private async Task<bool> WaitForLogAsync(string line)
    {
        var logs = Path.Combine(_game.AppDataFolder, "logs");
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < CheckTimeout)
        {
            if (Directory.Exists(logs) && Directory.EnumerateFiles(logs, "*.log").Any(file => ReadShared(file).Contains(line, StringComparison.Ordinal)))
            {
                return true;
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        return false;
    }

    // Serilog keeps the current log file open.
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