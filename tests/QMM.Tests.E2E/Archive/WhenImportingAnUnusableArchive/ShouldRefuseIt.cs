using QMM.Platform.Shared.Host.Services;
using QMM.Tests.E2E.Support.Models;
using QMM.Tests.E2E.Support.Services;

namespace QMM.Tests.E2E.Archive.WhenImportingAnUnusableArchive;

/// <summary>
/// Scenario S13, third part (spec "From archive", acceptance tests 23 and 24): an archive with an entry that climbs out
/// of the extraction folder (zip-slip), a zip without any <c>modmanifest.json</c> and (on Linux) a <c>.7z</c> are refused
/// with the reason, and nothing lands in the mods folder or outside it. No network.
/// </summary>
[NotInParallel(E2ETestGroup.Desktop)]
public class ShouldRefuseIt
{
    [Test]
    [Explicit]
    [Category("E2E")]
    [Arguments("zip-slip", "rejected")]
    [Arguments("no manifest", "No modmanifest.json found in")]
    public async Task WithTheReason(string kind, string reason) => await ImportAndExpectRefusalAsync(kind, reason);

    /// <summary>
    /// Linux only (the Windows job filters out the Linux category, so it isn't listed there as skipped): Windows' own
    /// file dialog opens a .7z like a folder (Explorer reads 7-Zip archives since Windows 11 23H2), so there a .7z only
    /// reaches QMM by drag and drop. A drag through OLE's DoDragDrop with SendInput was tried on the runner (PR 64) and
    /// dropped on QMM, but taking the foreground for the drag source handed the keyboard to the runner's console, so it
    /// was left out; the Windows drop path stays a manual check.
    /// </summary>
    [Test]
    [Explicit]
    [Category("E2E")]
    [Category("Linux")]
    public async Task WithTheReasonForA7z() => await ImportAndExpectRefusalAsync("7z", "Unpack it and use 'Add folder' instead");

    private static async Task ImportAndExpectRefusalAsync(string kind, string reason)
    {
        using var machine = new TestMachineFactory(new SystemEnvironment()).Create();
        var game = machine.Game;
        game.WriteSettings(withSteamCmdStub: true);
        game.SetSetting("trustNoticeAcknowledged", true);
        var builder = new ArchiveBuilder(game.Root);
        var archive = kind switch
        {
            "zip-slip" => builder.ZipSlip("e2e-slip.zip"),
            "no manifest" => builder.NoManifest("e2e-no-manifest.zip"),
            _ => builder.SevenZip("e2e-mod.7z"),
        };
        var qmm = await machine.StartQmmAsync();
        var screens = new QmmScreens(qmm);
        await screens.WaitForLibraryAsync(0);

        await screens.ImportArchiveAsync(archive);
        await screens.WaitForDialogAsync(reason);
        await screens.AnswerDialogAsync("Close");

        await Assert.That(Directory.EnumerateFileSystemEntries(game.ModsFolder)).IsEmpty();
        await Assert.That(Directory.EnumerateFiles(game.Root, "qmm-e2e-escaped.txt", SearchOption.AllDirectories)).IsEmpty();
    }
}