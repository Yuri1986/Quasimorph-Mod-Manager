using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenParsingStartupOptions;

public class ForSettingArguments
{
    [Test]
    public async Task NameValueArgumentsAreCollected()
    {
        var options = new StartupOptionsParser().Parse(["--LogLevel=Debug", "--version", "--=x", "LogLevel=Error", "--GameFolder="]);

        await Assert.That(options.ShowVersion).IsTrue();
        await Assert.That(options.SettingArguments).IsEquivalentTo(["--LogLevel=Debug", "--GameFolder="]);
    }

    [Test]
    public async Task WithoutThem_TheListIsEmpty()
    {
        var options = new StartupOptionsParser().Parse(["--exit-after-startup"]);

        await Assert.That(options.SettingArguments).IsEmpty();
    }
}