using QMM.Core.SteamCmd.Models;

namespace QMM.Tests.Unit.SteamCmd.WhenBootstrappingSteamCmd;

public sealed class ForWorkingDownload : BootstrapTestBase
{
    public ForWorkingDownload()
    {
        ServeArchive(SteamCmdLikeArchive());
        EnqueueRun(0, "[  0%] Checking for available updates...", "Update complete, launching...");
    }

    [Test]
    public async Task ExtractsMarksExecutablesAndRunsQuitOnce()
    {
        var result = await BootstrapAsync();

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(FileSystem.File.ReadAllText(FileSystem.Path.Combine(Folder, "steamcmd.sh"))).IsEqualTo("#!/bin/bash");
        await Assert.That(FileSystem.File.Exists(FileSystem.Path.Combine(Folder, "linux32", "libstdc++.so.6"))).IsTrue();
        await Assert.That(Marker.Marked).IsEquivalentTo(
            [FileSystem.Path.Combine(Folder, "steamcmd.sh"), FileSystem.Path.Combine(Folder, "linux32", "steamcmd")]);
        var run = Runner.Requests.Single();
        await Assert.That(run.FileName).IsEqualTo(FileSystem.Path.Combine(Folder, "steamcmd.sh"));
        await Assert.That(run.Arguments).IsEquivalentTo(["+quit"]);
        await Assert.That(run.WorkingDirectory).IsEqualTo(Folder);
    }

    [Test]
    public async Task DownloadsFromThePlatformsUrlAndDeletesTheArchive()
    {
        await BootstrapAsync();

        await Assert.That(Http.Requests.Single().RequestUri).IsEqualTo(Platform.ArchiveUri);
        await Assert.That(FileSystem.Directory.GetFiles(Folder).Select(path => FileSystem.Path.GetFileName(path)!))
            .IsEquivalentTo(["steamcmd.sh"]);
    }

    [Test]
    public async Task ReportsTheStagesInOrderEndingTheDownloadAtOneHundredPercent()
    {
        await BootstrapAsync();

        await Assert.That(Reported.Select(p => p.Stage).Distinct()).IsEquivalentTo(
            [
                SteamCmdBootstrapStage.Downloading,
                SteamCmdBootstrapStage.Verifying,
                SteamCmdBootstrapStage.Extracting,
                SteamCmdBootstrapStage.Updating,
            ]);
        await Assert.That(Reported.Last(p => p.Stage == SteamCmdBootstrapStage.Downloading).Fraction).IsEqualTo(1.0);
    }

    [Test]
    public async Task CreatesAMissingFolder()
    {
        var nested = FileSystem.Path.Combine(Folder, "deeper");

        var result = await BootstrapAsync(nested);

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(FileSystem.File.Exists(FileSystem.Path.Combine(nested, "steamcmd.sh"))).IsTrue();
    }
}