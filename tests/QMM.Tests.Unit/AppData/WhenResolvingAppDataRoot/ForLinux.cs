using QMM.Platform.Linux.AppData.Services;
using QMM.Platform.Linux.Host.Services;
using QMM.Tests.Common.Host.Services;

namespace QMM.Tests.Unit.AppData.WhenResolvingAppDataRoot;

// The rule only combines values from ISystemEnvironment, so it is checked on every OS.
public class ForLinux
{
    private static readonly string Home = Path.Combine(Path.GetTempPath(), "qmm-unit", "home");

    [Test]
    public async Task UsesXdgDataHome_WhenItIsAbsolute()
    {
        var dataHome = Path.Combine(Home, "data");
        var environment = new FakeSystemEnvironment()
            .WithVariable("XDG_DATA_HOME", dataHome)
            .WithFolder(Environment.SpecialFolder.UserProfile, Home);

        var root = new LinuxAppDataLocation(new XdgDirectories(environment)).GetDefaultRoot();

        await Assert.That(root).IsEqualTo(Path.Combine(dataHome, "quasimorph-mod-manager"));
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("relative/data")]
    public async Task FallsBackToLocalShare_WhenXdgDataHomeIsUnsetEmptyOrRelative(string? dataHome)
    {
        var environment = new FakeSystemEnvironment().WithFolder(Environment.SpecialFolder.UserProfile, Home);
        if (dataHome is not null)
        {
            environment.WithVariable("XDG_DATA_HOME", dataHome);
        }

        var root = new LinuxAppDataLocation(new XdgDirectories(environment)).GetDefaultRoot();

        await Assert.That(root).IsEqualTo(Path.Combine(Home, ".local", "share", "quasimorph-mod-manager"));
    }

    [Test]
    public async Task WithoutXdgDataHomeOrHome_Throws()
    {
        var location = new LinuxAppDataLocation(new XdgDirectories(new FakeSystemEnvironment()));

        await Assert.That(location.GetDefaultRoot).Throws<InvalidOperationException>();
    }
}