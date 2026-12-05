using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenParsingStartupOptions;

public class ForUpdateFeed
{
    [Test]
    public async Task ReadsTheFeedAfterTheSwitch()
    {
        var feed = Path.Combine(Path.GetTempPath(), "qmm-feed");

        var options = new StartupOptionsParser().Parse(["--update-feed", feed, "--exit-after-startup"]);

        await Assert.That(options.UpdateFeed).IsEqualTo(feed);
        await Assert.That(options.ExitAfterStartup).IsTrue();
        await Assert.That(options.SettingArguments).IsEmpty();
    }

    [Test]
    public async Task IgnoresTheSwitchWithoutAValue()
    {
        var options = new StartupOptionsParser().Parse(["--update-feed"]);

        await Assert.That(options).IsEqualTo(StartupOptions.Default);
    }
}