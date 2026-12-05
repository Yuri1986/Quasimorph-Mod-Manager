using System.IO.Abstractions;

using QMM.Core.SteamCmd.Models;
using QMM.Core.SteamCmd.Services;

namespace QMM.Tests.Integration.SteamCmd.WhenProbingDownloadFolderOnDisk;

/// <summary>
/// Issue #38's fallback on a real file system: a folder SteamCMD wrote counts only if its newest file is fresh.
/// </summary>
public sealed class ForWorkshopItemFolder : IDisposable
{
    private const ulong Id = 3348894966;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "qmm-steamcmd-probe-" + Guid.NewGuid().ToString("N"));
    private readonly SteamCmdDownloadFolderProbe _probe = new(new FileSystem(), new SteamCmdOptions());

    private string ItemFolder => Path.Combine(_root, "steamapps", "workshop", "content", "2059170", "3348894966");

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string WriteFile(string relative)
    {
        var file = Path.Combine(ItemFolder, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "mod");
        return file;
    }

    [Test]
    public async Task AFileWrittenAfterTheStart_IsFound()
    {
        var started = DateTimeOffset.UtcNow;
        _ = WriteFile(Path.Combine("Assets", "mod.dll"));

        await Assert.That(_probe.FindDownloadedItem(_root, Id, started)).IsEqualTo(ItemFolder);
    }

    [Test]
    public async Task OnlyOldFiles_AreNotFound()
    {
        var file = WriteFile("modmanifest.json");
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-1));

        await Assert.That(_probe.FindDownloadedItem(_root, Id, DateTimeOffset.UtcNow)).IsNull();
    }

    [Test]
    public async Task AMissingOrEmptyFolder_IsNotFound()
    {
        await Assert.That(_probe.FindDownloadedItem(_root, Id, DateTimeOffset.UtcNow.AddMinutes(-1))).IsNull();

        Directory.CreateDirectory(ItemFolder);

        await Assert.That(_probe.FindDownloadedItem(_root, Id, DateTimeOffset.UtcNow.AddMinutes(-1))).IsNull();
    }
}