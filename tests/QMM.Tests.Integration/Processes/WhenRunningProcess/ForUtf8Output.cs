using System.Text;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Processes.Models;
using QMM.Platform.Shared.Processes.Services;

namespace QMM.Tests.Integration.Processes.WhenRunningProcess;

/// <summary>
/// A program that writes UTF-8 (SteamCMD's localized lines) is read correctly when the request says UTF-8. Without
/// it, Windows decodes with the console code page: "dostępnych" became "dostÄ™pnych" in a log from 2026-12-09.
/// </summary>
public class ForUtf8Output
{
    // "Wyszukiwanie dostępnych aktualizacji…" as UTF-8 bytes, written raw so the child's own encoding doesn't matter.
    private const string Expected = "Wyszukiwanie dostępnych aktualizacji…";

    private static ProcessRequest RawUtf8Writer()
    {
        var bytes = Encoding.UTF8.GetBytes(Expected + "\n");
        if (OperatingSystem.IsWindows())
        {
            var list = string.Join(',', bytes.Select(b => b.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return new ProcessRequest(
                "powershell",
                ["-NoProfile", "-NonInteractive", "-Command", $"$b = [byte[]]({list}); $o = [Console]::OpenStandardOutput(); $o.Write($b, 0, $b.Length); $o.Flush()"],
                OutputEncoding: Encoding.UTF8);
        }

        var escaped = string.Concat(bytes.Select(b => $"\\{Convert.ToString(b, 8).PadLeft(3, '0')}"));
        return new ProcessRequest("sh", ["-c", $"printf '{escaped}'"], OutputEncoding: Encoding.UTF8);
    }

    [Test]
    public async Task TheLine_IsDecodedAsUtf8_OnEveryOs()
    {
        var lines = new List<ProcessOutputLine>();

        var exitCode = await new SystemProcessRunner(TimeProvider.System, NullLogger<SystemProcessRunner>.Instance)
            .RunAsync(RawUtf8Writer(), lines.Add, CancellationToken.None);

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(lines.Where(line => line.Stream == ProcessOutputStream.StandardOutput).Select(line => line.Text.TrimEnd('\r')))
            .IsEquivalentTo([Expected]);
    }
}