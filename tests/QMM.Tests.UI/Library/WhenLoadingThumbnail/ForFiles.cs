using System.IO.Abstractions.TestingHelpers;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Library.Services;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenLoadingThumbnail;

/// <summary>
/// The thumbnail loader decodes <c>thumbnail.png</c> off the UI thread at the asked width, and treats a missing or
/// broken file as no thumbnail.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ForFiles
{
    private readonly HeadlessSession _session;
    private readonly FakeFileSystem _fileSystem = new();
    private readonly string _path = Path.Combine(Path.GetTempPath(), "qmm-thumbnail", "thumbnail.png");

    public ForFiles(HeadlessSession session)
    {
        _session = session;
    }

    private ThumbnailLoader Loader() => new(_fileSystem, NullLogger<ThumbnailLoader>.Instance);

    [Test]
    public async Task AReadableImage_IsDecodedAtTheAskedWidth()
    {
        var width = await _session.Dispatch(async () =>
        {
            _fileSystem.AddFile(_path, new MockFileData(new SampleThumbnail(800, 400).PngBytes()));
            using var bitmap = await Loader().LoadAsync(_path, 480);
            return bitmap?.PixelSize.Width;
        });

        await Assert.That(width).IsEqualTo(480);
    }

    [Test]
    public async Task ABrokenImage_IsNoThumbnail()
    {
        var loaded = await _session.Dispatch(async () =>
        {
            _fileSystem.AddFile(_path, new MockFileData("not a png"));
            using var bitmap = await Loader().LoadAsync(_path, 480);
            return bitmap is not null;
        });

        await Assert.That(loaded).IsFalse();
    }

    [Test]
    public async Task AMissingFileOrNoPath_IsNoThumbnail()
    {
        var missing = await Loader().LoadAsync(_path, 480);
        var none = await Loader().LoadAsync(null, 480);

        await Assert.That(missing).IsNull();
        await Assert.That(none).IsNull();
    }

    [Test]
    public async Task ACancelledLoad_Throws()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.That(() => Loader().LoadAsync(_path, 480, cancellation.Token)).Throws<OperationCanceledException>();
    }
}