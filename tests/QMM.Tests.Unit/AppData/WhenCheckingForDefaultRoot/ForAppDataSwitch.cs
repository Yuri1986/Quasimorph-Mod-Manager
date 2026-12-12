using System.IO.Abstractions;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Unit.AppData.WhenCheckingForDefaultRoot;

public class ForAppDataSwitch
{
    private static readonly string DefaultRoot = Path.Combine(Path.GetTempPath(), "qmm-unit", "default-root");

    [Test]
    public async Task NoSwitch_IsTheDefault()
    {
        var paths = new AppDataPaths(new FileSystem(), new AppDataOptions(null), new FixedAppDataLocation(DefaultRoot), new PathContainment(new FileSystem(), new FixedAppDataLocation(DefaultRoot)));

        await Assert.That(paths.DefaultRoot).IsEqualTo(paths.Root);
    }

    [Test]
    public async Task SwitchToTheDefaultFolder_IsTheDefault_EvenWithATrailingSeparator()
    {
        var paths = new AppDataPaths(
            new FileSystem(),
            new AppDataOptions(DefaultRoot + Path.DirectorySeparatorChar),
            new FixedAppDataLocation(DefaultRoot), new PathContainment(new FileSystem(), new FixedAppDataLocation(DefaultRoot)));

        await Assert.That(paths.DefaultRoot).IsEqualTo(paths.Root);
    }

    [Test]
    public async Task SwitchToAnotherFolder_IsNotTheDefault()
    {
        var paths = new AppDataPaths(
            new FileSystem(),
            new AppDataOptions(Path.Combine(Path.GetTempPath(), "qmm-unit", "portable")),
            new FixedAppDataLocation(DefaultRoot), new PathContainment(new FileSystem(), new FixedAppDataLocation(DefaultRoot)));

        await Assert.That(paths.DefaultRoot).IsNull();
    }

    [Test]
    [Arguments(StringComparison.OrdinalIgnoreCase, true)]
    [Arguments(StringComparison.Ordinal, false)]
    public async Task OtherCase_FollowsThePlatformsPathComparison(StringComparison comparison, bool expected)
    {
        var location = new FixedAppDataLocation(DefaultRoot) { PathComparison = comparison };

        var paths = new AppDataPaths(new FileSystem(), new AppDataOptions(DefaultRoot.ToUpperInvariant()), location, new PathContainment(new FileSystem(), location));

        await Assert.That(paths.DefaultRoot is not null).IsEqualTo(expected);
    }

    [Test]
    public async Task SwitchWithoutAPlatformDefault_IsNotTheDefault()
    {
        var location = Substitute.For<IAppDataLocation>();
        location.GetDefaultRoot().Returns(_ => throw new InvalidOperationException("No home folder."));

        var paths = new AppDataPaths(new FileSystem(), new AppDataOptions(DefaultRoot), location, new PathContainment(new FileSystem(), location));

        await Assert.That(paths.DefaultRoot).IsNull();
    }
}