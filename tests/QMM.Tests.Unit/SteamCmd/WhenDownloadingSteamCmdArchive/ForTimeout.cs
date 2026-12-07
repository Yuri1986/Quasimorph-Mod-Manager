using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.Http.Abstractions;
using QMM.Core.Http.Exceptions;
using QMM.Core.SteamCmd.Services;
using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenDownloadingSteamCmdArchive;

public class ForTimeout : SteamCmdTestBase
{
    [Test]
    public async Task TheError_KeepsTheTimeoutAsItsCauseAndThePartialFileGoes()
    {
        var timedOut = new HttpRequestTimedOutException("timed out");
        var requests = Substitute.For<IHttpRequestTimeout>();
        requests.RunAsync(Arg.Any<TimeSpan>(), Arg.Any<Func<HttpClient, CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(timedOut);
        FileSystem.Directory.CreateDirectory(Folder);
        var file = FileSystem.Path.Combine(Folder, "steamcmd.zip");
        FileSystem.File.WriteAllText(file, "partial");
        var downloader = new SteamCmdArchiveDownloader(
            requests,
            new LimitedStreamCopier(FileSystem),
            FileSystem,
            Platform,
            Options,
            NullLogger<SteamCmdArchiveDownloader>.Instance);

        var error = await Assert.That(() => downloader.DownloadAsync(file, null, CancellationToken.None))
            .Throws<HttpRequestException>();

        await Assert.That(error!.Message).StartsWith("the download didn't finish within");
        await Assert.That(error.InnerException).IsSameReferenceAs(timedOut);
        await Assert.That(FileSystem.File.Exists(file)).IsFalse();
    }
}