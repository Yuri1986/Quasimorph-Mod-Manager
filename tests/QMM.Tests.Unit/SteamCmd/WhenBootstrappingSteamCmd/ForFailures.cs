using System.Net;

using QMM.Tests.Common.Http.Services;
using QMM.Tests.Common.SteamCmd.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenBootstrappingSteamCmd;

public sealed class ForFailures : BootstrapTestBase
{
    [Test]
    public async Task Missing32BitLibrariesGiveTheDistroHint()
    {
        ServeArchive(SteamCmdLikeArchive());
        EnqueueRun(127, SteamCmdOutputSamples.Missing32BitLoader);

        var result = await BootstrapAsync();

        await Assert.That(result.IsSuccess).IsFalse();
        await Assert.That(result.Problem!.Hint).IsEqualTo(FakeSteamCmdPlatform.Hint);
    }

    [Test]
    public async Task AMissingSharedLibraryGivesTheHintToo()
    {
        ServeArchive(SteamCmdLikeArchive());
        EnqueueRun(127, SteamCmdOutputSamples.Missing32BitLibrary);

        var result = await BootstrapAsync();

        await Assert.That(result.Problem!.Message).IsEqualTo("SteamCMD can't start because system libraries are missing.");
    }

    [Test]
    public async Task TwoNonZeroExitsFail()
    {
        ServeArchive(SteamCmdLikeArchive());
        EnqueueRun(7, "Update complete, launching...");
        EnqueueRun(8, "Something went wrong");

        var result = await BootstrapAsync();

        await Assert.That(result.Problem!.Message)
            .IsEqualTo("SteamCMD's first update failed (exit code 8). Its output is in the log.");
    }

    [Test]
    public async Task AnHttpErrorFailsWithoutRunningAnything()
    {
        Http = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        var result = await BootstrapAsync();

        await Assert.That(result.Problem!.Message).StartsWith("SteamCMD couldn't be downloaded:");
        await Assert.That(Runner.Requests).IsEmpty();
        await Assert.That(FileSystem.Directory.GetFiles(Folder)).IsEmpty();
    }

    [Test]
    public async Task AnArchiveWithoutTheExecutableFails()
    {
        ServeArchive(new TestArchiveBuilder().File("readme.txt", "hi").ToTarGz());

        var result = await BootstrapAsync();

        await Assert.That(result.Problem!.Message).IsEqualTo("The SteamCMD archive doesn't contain steamcmd.sh.");
        await Assert.That(Runner.Requests).IsEmpty();
    }

    [Test]
    public async Task ADamagedArchiveFails()
    {
        ServeArchive([1, 2, 3, 4]);

        var result = await BootstrapAsync();

        await Assert.That(result.Problem!.Message).StartsWith("The SteamCMD archive is damaged");
    }

    [Test]
    public async Task ADownloadShorterThanItsContentLengthFails()
    {
        var archive = SteamCmdLikeArchive();
        Http = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(archive[..10]) { Headers = { ContentLength = archive.Length } },
        });

        var result = await BootstrapAsync();

        await Assert.That(result.Problem!.Message)
            .IsEqualTo($"SteamCMD couldn't be downloaded: the download ended after 10 of {archive.Length} bytes");
        await Assert.That(Runner.Requests).IsEmpty();
        await Assert.That(FileSystem.Directory.GetFiles(Folder)).IsEmpty();
    }

    [Test]
    public async Task ADamagedDownloadLeavesAnInstalledSteamCmdAlone()
    {
        var steamCmd = FileSystem.Path.Combine(Folder, "steamcmd.sh");
        FileSystem.Directory.CreateDirectory(Folder);
        FileSystem.File.WriteAllText(steamCmd, "working");
        var whole = new TestArchiveBuilder()
            .File("steamcmd.sh", "#!/bin/bash", executable: true)
            .File("linux32/steamcmd", new string('x', 20000), executable: true)
            .ToTarGz();
        ServeArchive(whole[..(whole.Length / 2)]);

        var result = await BootstrapAsync();

        await Assert.That(result.Problem!.Message).StartsWith("The SteamCMD archive is damaged");
        await Assert.That(FileSystem.File.ReadAllText(steamCmd)).IsEqualTo("working");
        await Assert.That(FileSystem.Directory.Exists(FileSystem.Path.Combine(Folder, "linux32"))).IsFalse();
    }

    [Test]
    public async Task ARelativeFolderIsRefused()
    {
        var result = await BootstrapAsync("steamcmd");

        await Assert.That(result.Problem!.Message).IsEqualTo("SteamCMD folder: steamcmd isn't an absolute path");
        await Assert.That(Http.Requests).IsEmpty();
    }

    [Test]
    public async Task CancellingStopsAndLeavesNoArchive()
    {
        ServeArchive(SteamCmdLikeArchive());
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.That(() => CreateBootstrapper().BootstrapAsync(Folder, null, cancellation.Token))
            .Throws<OperationCanceledException>();
        await Assert.That(FileSystem.Directory.GetFiles(Folder)).IsEmpty();
    }
}