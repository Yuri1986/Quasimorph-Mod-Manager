using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;

using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Unit.Support.AppData.Services;

namespace QMM.Tests.Unit.AppData.WhenResolvingAppDataRoot;

public class ForAppDataSwitch
{
    private static readonly string DefaultRoot = Path.Combine(Path.GetTempPath(), "qmm-unit", "default-root");

    private static readonly FixedAppDataLocation Location = new(DefaultRoot);

    [Test]
    public async Task NoSwitch_UsesThePlatformDefault()
    {
        var paths = new AppDataPaths(new FileSystem(), new AppDataOptions(null), Location, new PathContainment(new FileSystem(), Location));

        await Assert.That(paths.Root).IsEqualTo(DefaultRoot);
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public async Task BlankSwitch_UsesThePlatformDefault(string rootOverride)
    {
        var paths = new AppDataPaths(new FileSystem(), new AppDataOptions(rootOverride), Location, new PathContainment(new FileSystem(), Location));

        await Assert.That(paths.Root).IsEqualTo(DefaultRoot);
    }

    [Test]
    public async Task Switch_RoutesEveryPathUnderTheFolder()
    {
        var overrideRoot = Path.Combine(Path.GetTempPath(), "qmm-unit", "portable");

        var paths = new AppDataPaths(new FileSystem(), new AppDataOptions(overrideRoot), Location, new PathContainment(new FileSystem(), Location));

        await Assert.That(paths.Root).IsEqualTo(overrideRoot);
        await Assert.That(paths.NamedPaths()).IsEquivalentTo(
        [
            Path.Combine(overrideRoot, "settings.json"),
            Path.Combine(overrideRoot, "state.json"),
            Path.Combine(overrideRoot, "queue.json"),
            Path.Combine(overrideRoot, "logs"),
            Path.Combine(overrideRoot, "staging"),
            Path.Combine(overrideRoot, "trash"),
            Path.Combine(overrideRoot, "secrets"),
            Path.Combine(overrideRoot, "github-cache.json"),
            Path.Combine(overrideRoot, "webview"),
            Path.Combine(overrideRoot, "steamcmd"),
            Path.Combine(overrideRoot, "workshop.js"),
        ]);
    }

    [Test]
    public async Task RelativeSwitch_IsMadeAbsolute()
    {
        var paths = new AppDataPaths(new FileSystem(), new AppDataOptions(Path.Combine("portable", "data")), Location, new PathContainment(new FileSystem(), Location));

        await Assert.That(Path.IsPathFullyQualified(paths.Root)).IsTrue();
        await Assert.That(paths.Root).IsEqualTo(Path.GetFullPath(Path.Combine("portable", "data")));
    }

    [Test]
    public async Task RelativeSwitch_IsResolvedAgainstTheFileSystemsCurrentFolder()
    {
        var current = Path.Combine(Path.GetTempPath(), "qmm-unit", "current");
        var fileSystem = new MockFileSystem(new Dictionary<string, MockFileData>(), current);

        var paths = new AppDataPaths(fileSystem, new AppDataOptions(Path.Combine("portable", "data")), Location, new PathContainment(new FileSystem(), Location));

        await Assert.That(paths.Root).IsEqualTo(Path.Combine(current, "portable", "data"));
        await Assert.That(paths.SettingsFile).IsEqualTo(Path.Combine(current, "portable", "data", "settings.json"));
    }
}