using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.Http.Abstractions;
using QMM.Core.SteamCmd.Services;
using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingSteamCmdArchive;

public class ForCancellation : SteamCmdTestBase
{
    [Test]
    public async Task ThePartialFileGoes_AndTheCancelPropagates()
    {
        var requests = Substitute.For<IHttpRequestTimeout>();
        requests.RunAsync(Arg.Any<TimeSpan>(), Arg.Any<Func<HttpClient, CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());
        var file = WritePartialFile();

        await Assert.That(() => Downloader(requests).DownloadAsync(file, null, CancellationToken.None))
            .Throws<OperationCanceledException>();

        await Assert.That(FileSystem.File.Exists(file)).IsFalse();
    }

    [Test]
    public async Task AFinishedDownload_KeepsTheFile()
    {
        var requests = Substitute.For<IHttpRequestTimeout>();
        requests.RunAsync(Arg.Any<TimeSpan>(), Arg.Any<Func<HttpClient, CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var file = WritePartialFile();

        await Downloader(requests).DownloadAsync(file, null, CancellationToken.None);

        await Assert.That(FileSystem.File.Exists(file)).IsTrue();
    }

    private string WritePartialFile()
    {
        FileSystem.Directory.CreateDirectory(Folder);
        var file = FileSystem.Path.Combine(Folder, "steamcmd.zip");
        FileSystem.File.WriteAllText(file, "partial");
        return file;
    }

    private SteamCmdArchiveDownloader Downloader(IHttpRequestTimeout requests) =>
        new(
            requests,
            new LimitedStreamCopier(FileSystem),
            FileSystem,
            Platform,
            Options,
            NullLogger<SteamCmdArchiveDownloader>.Instance);
}