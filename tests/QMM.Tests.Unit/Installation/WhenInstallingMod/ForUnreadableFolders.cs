using QMM.Core.Installation.Exceptions;
using QMM.Tests.Common.Installation.Services;

namespace QMM.Tests.Unit.Installation.WhenInstallingMod;

/// <summary>
/// A file-system failure before the swap fails the install with <see cref="ModInstallException" />, which every
/// caller turns into one failed mod, so a run of several mods goes on.
/// </summary>
public class ForUnreadableFolders : InstallTestBase
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnUnlistableModsFolder_IsAnInstallFailure_AndChangesNothing(bool deniedAccess)
    {
        var source = Pipeline.Stage("3348894966", "DoubleBackpack", "Double Backpack Size", 3348894966);
        FileSystem.EnumerateDirectoriesFault = path => path == Pipeline.ModsFolder
            ? deniedAccess ? new UnauthorizedAccessException("Access denied.") : new IOException("The device isn't ready.")
            : null;

        var exception = await Assert.ThrowsAsync<ModInstallException>(() => Pipeline.Installer.InstallAsync(source));

        await Assert.That(exception!.Message)
            .IsEqualTo($"Couldn't read the mods folder {Pipeline.ModsFolder}: {(deniedAccess ? "Access denied." : "The device isn't ready.")}");
        FileSystem.EnumerateDirectoriesFault = null;
        await Assert.That(FileSystem.Directory.GetDirectories(Pipeline.ModsFolder)).IsEmpty();
        await Assert.That(await Pipeline.StateStore.LoadAsync()).IsEmpty();
    }

    [Test]
    public async Task AnUnlistableDownload_IsAnInstallFailure()
    {
        var empty = FileSystem.Path.Combine(Pipeline.StagingFolder, "Empty");
        FileSystem.Directory.CreateDirectory(empty);
        var source = new FakeModSource(FileSystem, empty, "Double Backpack Size", 3348894966);
        FileSystem.EnumerateDirectoriesFault = path => path == empty ? new IOException("The device isn't ready.") : null;

        var exception = await Assert.ThrowsAsync<ModInstallException>(() => Pipeline.Installer.InstallAsync(source));

        await Assert.That(exception!.Message).IsEqualTo($"Couldn't read the mod in {empty}: The device isn't ready.");
    }
}