using System.Formats.Tar;
using System.IO.Compression;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// One real SteamCMD per test run, shared by the scenarios that download from the Workshop, so only the first one
/// waits for Valve's CDN and SteamCMD's self-update. It lives in a temp folder outside every fake install; the scenario
/// that tests QMM's own SteamCMD download (<c>Queue/WhenAddingById</c>) doesn't use it.
/// </summary>
public sealed class SteamCmdCache
{
    private static readonly Uri WindowsArchive = new("https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip");
    private static readonly Uri LinuxArchive = new("https://steamcdn-a.akamaihd.net/client/installer/steamcmd_linux.tar.gz");

    private readonly HttpClient _http;

    public SteamCmdCache(HttpClient http)
    {
        _http = http;
    }

    /// <summary>
    /// The shared folder.
    /// </summary>
    public static string Folder { get; } = Path.Combine(Path.GetTempPath(), "qmm-e2e-steamcmd");

    private static string Executable => Path.Combine(Folder, OperatingSystem.IsWindows() ? "steamcmd.exe" : "steamcmd.sh");

    /// <summary>
    /// Downloads and unpacks SteamCMD into <see cref="Folder" /> unless an earlier scenario did, and returns a copy of it
    /// in <paramref name="destination" /> when given (a scenario that deletes its SteamCMD), otherwise the shared folder.
    /// </summary>
    public async Task<string> PrepareAsync(string? destination = null, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(Executable))
        {
            Directory.CreateDirectory(Folder);
            await using var archive = await _http.GetStreamAsync(OperatingSystem.IsWindows() ? WindowsArchive : LinuxArchive, cancellationToken);
            if (OperatingSystem.IsWindows())
            {
                await ZipFile.ExtractToDirectoryAsync(archive, Folder, overwriteFiles: true, cancellationToken);
            }
            else
            {
                // TarFile keeps the archive's Unix modes, so steamcmd.sh and linux32/steamcmd stay executable.
                await using var gzip = new GZipStream(archive, CompressionMode.Decompress);
                await TarFile.ExtractToDirectoryAsync(gzip, Folder, overwriteFiles: true, cancellationToken);
            }
        }

        // Every scenario starts with no Workshop download state: a manifest left by an earlier scenario, whose content
        // QMM has since cleaned up, makes SteamCMD fail the same item again ("Failure", then "Busy").
        var workshop = Path.Combine(Folder, "steamapps", "workshop");
        if (Directory.Exists(workshop))
        {
            Directory.Delete(workshop, recursive: true);
        }

        if (destination is null)
        {
            return Folder;
        }

        Copy(Folder, destination);
        return destination;
    }

    private static void Copy(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            var target = Path.Combine(destination, Path.GetFileName(file));
            File.Copy(file, target, overwrite: true);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(target, File.GetUnixFileMode(file));
            }
        }

        foreach (var directory in Directory.EnumerateDirectories(source))
        {
            Copy(directory, Path.Combine(destination, Path.GetFileName(directory)));
        }
    }
}