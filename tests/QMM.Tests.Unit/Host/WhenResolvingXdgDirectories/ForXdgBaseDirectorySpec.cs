using QMM.Core.Host.Exceptions;
using QMM.Platform.Linux.Host.Services;
using QMM.Tests.Common.Host.Services;

namespace QMM.Tests.Unit.Host.WhenResolvingXdgDirectories;

// The rule only combines values from ISystemEnvironment, so it is checked on every OS.
public class ForXdgBaseDirectorySpec
{
    private static readonly string Home = Path.Combine(Path.GetTempPath(), "qmm-unit", "home");

    [Test]
    public async Task Home_IsTheUserProfile()
    {
        var xdg = new XdgDirectories(new FakeSystemEnvironment().WithFolder(Environment.SpecialFolder.UserProfile, Home));

        await Assert.That(xdg.Home).IsEqualTo(Home);
    }

    [Test]
    public async Task WithoutAHomeFolder_HomeThrows()
    {
        var xdg = new XdgDirectories(new FakeSystemEnvironment());

        var exception = await Assert.That(() => xdg.Home).Throws<HomeFolderNotFoundException>();

        await Assert.That(exception!.Message).IsEqualTo("The home folder is unknown.");
        await Assert.That(exception).IsAssignableTo<IOException>();
    }

    [Test]
    [Arguments("XDG_DATA_HOME")]
    [Arguments("XDG_CONFIG_HOME")]
    [Arguments("XDG_CACHE_HOME")]
    [Arguments("XDG_STATE_HOME")]
    public async Task AnAbsoluteVariable_IsUsed(string variable)
    {
        var custom = Path.Combine(Home, "custom");
        var environment = new FakeSystemEnvironment()
            .WithFolder(Environment.SpecialFolder.UserProfile, Home)
            .WithVariable(variable, custom);

        await Assert.That(Read(new XdgDirectories(environment), variable)).IsEqualTo(custom);
    }

    [Test]
    [Arguments("XDG_DATA_HOME")]
    [Arguments("XDG_CONFIG_HOME")]
    [Arguments("XDG_CACHE_HOME")]
    [Arguments("XDG_STATE_HOME")]
    public async Task AnAbsoluteVariable_IsUsedEvenWithoutAHomeFolder(string variable)
    {
        var custom = Path.Combine(Home, "custom");
        var environment = new FakeSystemEnvironment().WithVariable(variable, custom);

        await Assert.That(Read(new XdgDirectories(environment), variable)).IsEqualTo(custom);
    }

    [Test]
    [Arguments("XDG_DATA_HOME", ".local/share")]
    [Arguments("XDG_CONFIG_HOME", ".config")]
    [Arguments("XDG_CACHE_HOME", ".cache")]
    [Arguments("XDG_STATE_HOME", ".local/state")]
    public async Task AnUnsetEmptyOrRelativeVariable_FallsBackToTheDefaultUnderHome(string variable, string defaultFolder)
    {
        var expected = Path.Combine([Home, .. defaultFolder.Split('/')]);
        foreach (var value in new string?[] { null, string.Empty, Path.Combine("relative", "folder") })
        {
            var environment = new FakeSystemEnvironment().WithFolder(Environment.SpecialFolder.UserProfile, Home);
            if (value is not null)
            {
                environment.WithVariable(variable, value);
            }

            await Assert.That(Read(new XdgDirectories(environment), variable)).IsEqualTo(expected);
        }
    }

    [Test]
    [Arguments("XDG_DATA_HOME")]
    [Arguments("XDG_CONFIG_HOME")]
    [Arguments("XDG_CACHE_HOME")]
    [Arguments("XDG_STATE_HOME")]
    public async Task WithoutTheVariableOrAHomeFolder_Throws(string variable)
    {
        var xdg = new XdgDirectories(new FakeSystemEnvironment().WithVariable(variable, "relative"));

        await Assert.That(() => Read(xdg, variable)).Throws<HomeFolderNotFoundException>();
    }

    private static string Read(XdgDirectories xdg, string variable) => variable switch
    {
        "XDG_DATA_HOME" => xdg.DataHome,
        "XDG_CONFIG_HOME" => xdg.ConfigHome,
        "XDG_CACHE_HOME" => xdg.CacheHome,
        "XDG_STATE_HOME" => xdg.StateHome,
        _ => throw new ArgumentOutOfRangeException(nameof(variable)),
    };
}