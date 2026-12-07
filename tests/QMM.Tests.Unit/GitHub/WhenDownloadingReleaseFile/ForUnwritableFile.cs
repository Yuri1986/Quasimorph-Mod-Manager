using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Archives.Models;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.GitHub.Exceptions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Http.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.GitHub.WhenDownloadingReleaseFile;

public class ForUnwritableFile
{
    [Test]
    public async Task ADeniedFile_IsADownloadFailure_SoOnlyThisModFails()
    {
        var fileSystem = new FakeFileSystem();
        var folder = fileSystem.Path.Combine(fileSystem.Path.GetTempPath(), "qmm-download");
        fileSystem.Directory.CreateDirectory(folder);
        var file = fileSystem.Path.Combine(folder, "Mod.zip");
        fileSystem.CreateFault = path => path == file ? new UnauthorizedAccessException("Access to the path is denied.") : null;
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) });
        var downloader = new GitHubDownloader(
            new HttpRequestTimeout(new StubHttpClientFactory(handler), TimeProvider.System),
            fileSystem,
            new LimitedStreamCopier(fileSystem),
            Substitute.For<IGitHubTokenStore>(),
            new GitHubApiOptions(),
            ArchiveLimits.Default,
            NullLogger<GitHubDownloader>.Instance);

        var exception = await Assert.ThrowsAsync<GitHubDownloadException>(
            () => downloader.DownloadAsync(new Uri("https://example.invalid/Mod.zip"), file, null, CancellationToken.None));

        await Assert.That(exception!.Message).IsEqualTo("Couldn't download Mod.zip: Access to the path is denied.");
        await Assert.That(exception.InnerException).IsTypeOf<UnauthorizedAccessException>();
    }
}