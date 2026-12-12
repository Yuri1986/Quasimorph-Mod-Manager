using System.IO.Abstractions;
using System.Net;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Archives.Models;
using QMM.Core.GitHub.Exceptions;
using QMM.Core.GitHub.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Http.Services;
using QMM.Tests.Common.Import.Services;

namespace QMM.Tests.Integration.GitHub.WhenDownloadingReleaseFileOnDisk;

/// <summary>
/// The size cap of a release download, with the real downloader writing to a real temp folder.
/// </summary>
public sealed class ForFileOverTheSizeCap : IDisposable
{
    private const string AssetUrl = "https://github.com/NBKRedSpy/QM_SortToTabs/releases/download/v1.5.2/QM_SortToTabs.zip";

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("qmm-it-github-download-");
    private readonly FileSystem _fileSystem = new();

    [Test]
    public async Task TheDownload_FailsWithoutWritingTheFile()
    {
        var handler = new StubHttpMessageHandler(request => request.RequestUri!.AbsoluteUri == AssetUrl
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[2048]) }
            : new HttpResponseMessage(HttpStatusCode.NotFound));
        var import = new ImportFixture(_fileSystem, _root.FullName, new ArchiveLimits(1024, 10));
        var downloader = new GitHubDownloader(
            new HttpRequestTimeout(new StubHttpClientFactory(handler), TimeProvider.System),
            _fileSystem,
            new LimitedStreamCopier(_fileSystem),
            new FakeGitHubTokenStore(),
            new GitHubApiOptions(),
            import.Limits,
            NullLogger<GitHubDownloader>.Instance);
        var file = Path.Combine(import.Root, "big.zip");

        var exception = await Assert.ThrowsAsync<GitHubDownloadException>(
            () => downloader.DownloadAsync(new Uri(AssetUrl), file, null, CancellationToken.None));

        await Assert.That(exception!.Message).IsEqualTo($"big.zip is larger than {import.Limits.MaxTotalSizeText}, so it wasn't downloaded.");
        await Assert.That(File.Exists(file)).IsFalse();
    }

    public void Dispose()
    {
        _root.Delete(recursive: true);
        GC.SuppressFinalize(this);
    }
}