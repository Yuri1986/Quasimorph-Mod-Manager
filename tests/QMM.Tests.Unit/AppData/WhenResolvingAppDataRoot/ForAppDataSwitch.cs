using QMM.Core.AppData.Abstractions;
using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;

namespace QMM.Tests.Unit.AppData.WhenResolvingAppDataRoot;

public class ForAppDataSwitch
{
    private static readonly string DefaultRoot = Path.Combine(Path.GetTempPath(), "qmm-unit", "default-root");

    private static readonly FakeAppDataLocation Location = new(DefaultRoot);

    [Test]
    public async Task NoSwitch_UsesThePlatformDefault()
    {
        var paths = new AppDataPaths(new AppDataOptions(null), Location);

        await Assert.That(paths.Root).IsEqualTo(DefaultRoot);
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public async Task BlankSwitch_UsesThePlatformDefault(string rootOverride)
    {
        var paths = new AppDataPaths(new AppDataOptions(rootOverride), Location);

        await Assert.That(paths.Root).IsEqualTo(DefaultRoot);
    }

    [Test]
    public async Task Switch_RoutesEveryPathUnderTheFolder()
    {
        var overrideRoot = Path.Combine(Path.GetTempPath(), "qmm-unit", "portable");

        var paths = new AppDataPaths(new AppDataOptions(overrideRoot), Location);

        await Assert.That(paths.Root).IsEqualTo(overrideRoot);
        await Assert.That(paths.NamedPaths()).IsEquivalentTo(
        [
            Path.Combine(overrideRoot, "settings.json"),
            Path.Combine(overrideRoot, "state.json"),
            Path.Combine(overrideRoot, "queue.json"),
            Path.Combine(overrideRoot, "logs"),
            Path.Combine(overrideRoot, "staging"),
            Path.Combine(overrideRoot, "trash"),
            Path.Combine(overrideRoot, "update"),
            Path.Combine(overrideRoot, "webview"),
            Path.Combine(overrideRoot, "steamcmd"),
            Path.Combine(overrideRoot, "workshop.js"),
        ]);
    }

    [Test]
    public async Task RelativeSwitch_IsMadeAbsolute()
    {
        var paths = new AppDataPaths(new AppDataOptions(Path.Combine("portable", "data")), Location);

        await Assert.That(Path.IsPathFullyQualified(paths.Root)).IsTrue();
        await Assert.That(paths.Root).IsEqualTo(Path.GetFullPath(Path.Combine("portable", "data")));
    }

    private sealed class FakeAppDataLocation : IAppDataLocation
    {
        private readonly string _root;

        public FakeAppDataLocation(string root)
        {
            _root = root;
        }

        public string GetDefaultRoot() => _root;
    }
}