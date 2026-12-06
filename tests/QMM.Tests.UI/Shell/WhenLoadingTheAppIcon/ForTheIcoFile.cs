using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Shell.WhenLoadingTheAppIcon;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ForTheIcoFile
{
    private readonly HeadlessSession _session;

    public ForTheIcoFile(HeadlessSession session)
    {
        _session = session;
    }

    // Skia decodes the window icon on Linux; it must pick the 256 px frame, not a blurry 16 px one (issue #75).
    [Test]
    public async Task DecodesTheLargestFrame()
    {
        var size = await _session.Dispatch(() =>
        {
            using var stream = AssetLoader.Open(new Uri("avares://QMM/Assets/QMM.ico"));
            using var bitmap = new Bitmap(stream);
            return bitmap.PixelSize;
        });

        await Assert.That(size).IsEqualTo(new PixelSize(256, 256));
    }
}