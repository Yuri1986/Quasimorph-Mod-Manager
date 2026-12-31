using System.Diagnostics;
using System.Text.RegularExpressions;

using QMM.Core.Versioning.Models;
using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Packaging.WhenCheckingGitHubForUpdates;

/// <summary>
/// Post-release verification (plan 131): an installed copy of a published release asks the real GitHub, anonymously
/// and with no <c>--update-feed</c>, for QMM updates at startup. A copy of the previous release must be offered the
/// release just published, and a copy of that release must find itself up to date. A copy may instead be offered a
/// release that SemVer orders above the one just published, because no channel offers a lower version than the
/// highest it sees: while <c>1.0.0-rc.1</c> is out, a developer build <c>1.0.0-dev.6</c> published after it is below
/// it, and every copy is offered the release candidate (accepted by the maintainer, 2026-12-09). Only QMM's log is read, not its
/// window, so older releases whose controls differ still pass. Runs in <c>post-release.yml</c> only
/// (<c>[Category("PostRelease")]</c>), against releases that exist on GitHub; Category E2E keeps it out of the default
/// test runs, and the E2E jobs leave out Category PostRelease.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public partial class ForThePublishedRelease : IDisposable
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
        var published = Parse(settings.PublishedVersion);
        var isPublished = running == settings.PublishedVersion;
        _game.WriteSettings(withSteamCmdStub: true);
        _game.SetSetting("checkQmmUpdatesOnStartup", true);

        using var qmm = Process.Start(new ProcessStartInfo(settings.AppPath) { ArgumentList = { "--app-data", _game.AppDataFolder } })!;
        try
        {
            var answer = await WaitForAnswerAsync();
            var expected = isPublished
                ? $"\"QMM {settings.PublishedVersion} is up to date\" or a version above it is available"
                : $"\"QMM {settings.PublishedVersion} is available\" or a version above it";
            var passed = answer switch
            {
                null => false,
                { Offered: { } offered } => isPublished ? offered > published : offered >= published,
                _ => isPublished,
            };
            await Assert.That(passed).IsTrue()
                .Because($"QMM {running} should log {expected}{new QmmLogReader(_game.AppDataFolder).Tail()}");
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

    private static SemanticVersion Parse(string text) =>
        SemanticVersion.TryParse(text, out var version) ? version : throw new InvalidOperationException($"'{text}' isn't a version");

    // The first answer of the startup update check in QMM's log: the version offered, or that QMM is up to date.
    private async Task<UpdateAnswer?> WaitForAnswerAsync()
    {
        var logs = Path.Combine(_game.AppDataFolder, "logs");
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < CheckTimeout)
        {
            if (Directory.Exists(logs))
            {
                foreach (var file in Directory.EnumerateFiles(logs, "*.log"))
                {
                    var text = ReadShared(file);
                    var available = AvailableLine().Match(text);
                    if (available.Success)
                    {
                        return new UpdateAnswer(Parse(available.Groups[1].Value));
                    }

                    if (UpToDateLine().IsMatch(text))
                    {
                        return new UpdateAnswer(null);
                    }
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        return null;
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

    [GeneratedRegex(@"QMM (\S+) is available")]
    private static partial Regex AvailableLine();

    [GeneratedRegex(@"QMM \S+ is up to date")]
    private static partial Regex UpToDateLine();

    // Offered is the version QMM offers, or null when it found itself up to date.
    private sealed record UpdateAnswer(SemanticVersion? Offered);
}