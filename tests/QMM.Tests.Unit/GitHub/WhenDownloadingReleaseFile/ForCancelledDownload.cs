using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Archives.Models;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Http.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.GitHub.WhenDownloadingReleaseFile;

public class ForCancelledDownload
{
    [Test]
    public async Task ThePartlyWrittenFile_IsDeleted_AndTheCancelPropagates()
    {
        var fileSystem = new FakeFileSystem();
        var folder = fileSystem.Path.Combine(fileSystem.Path.GetTempPath(), "qmm-download");
        fileSystem.Directory.CreateDirectory(folder);
        var file = fileSystem.Path.Combine(folder, "Mod.zip");
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) });
        var downloader = new GitHubDownloader(
            new HttpRequestTimeout(new StubHttpClientFactory(handler), TimeProvider.System),
            fileSystem,
            new LimitedStreamCopier(fileSystem),
            Substitute.For<IGitHubTokenStore>(),
            new GitHubApiOptions(),
            ArchiveLimits.Default,
            NullLogger<GitHubDownloader>.Instance);
        using var cancellation = new CancellationTokenSource();
        var fileExistedWhenCancelled = false;
        var progress = Substitute.For<IProgress<GitHubDownloadProgress>>();
        progress.When(p => p.Report(Arg.Any<GitHubDownloadProgress>())).Do(_ =>
        {
            fileExistedWhenCancelled = fileSystem.File.Exists(file);
            cancellation.Cancel();
        });

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => downloader.DownloadAsync(new Uri("https://example.invalid/Mod.zip"), file, progress, cancellation.Token));

        await Assert.That(fileExistedWhenCancelled).IsTrue();
        await Assert.That(fileSystem.File.Exists(file)).IsFalse();
    }
}