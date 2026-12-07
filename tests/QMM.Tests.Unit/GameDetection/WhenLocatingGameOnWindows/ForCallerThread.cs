using QMM.Core.GameDetection.Models;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.GameDetection.WhenLocatingGameOnWindows;

// The registry and drive checks are synchronous; detection still mustn't block the caller (the UI thread).
public sealed class ForCallerThread : WindowsLocatorTestBase, IDisposable
{
    private readonly BlockingGate _gate = new();

    public void Dispose() => _gate.Dispose();

    [Test]
    public async Task TheSynchronousSourcesRunOffTheCallersThread()
    {
        var install = AddFolder(DriveD, "Games", "Quasimorph");
        Registry.WithValue(Wow64Key, "path", install);
        Registry.BeforeRead = _gate.Wait;
        IReadOnlyList<DetectedFolder> found = [];

        var returned = await _gate.ReturnsWhileClosedAsync(async () => found = await CreateLocator().FindAsync());

        await Assert.That(returned).IsTrue();
        await Assert.That(found).IsEquivalentTo([new DetectedFolder(install, DetectionSource.GogRegistry)]);
    }
}