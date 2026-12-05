using QMM.App.Startup.Models;
using QMM.App.Startup.Services;

namespace QMM.Tests.Unit.Startup.WhenParsingStartupOptions;

public class ForGitHubApi
{
    [Test]
    public async Task ReadsTheAddressWithATrailingSlash()
    {
        var options = new StartupOptionsParser().Parse(["--github-api", "http://127.0.0.1:5123/api", "--exit-after-startup"]);

        await Assert.That(options.GitHubApi).IsEqualTo(new Uri("http://127.0.0.1:5123/api/"));
        await Assert.That(options.ExitAfterStartup).IsTrue();
    }

    [Test]
    [Arguments("not a url")]
    [Arguments("ftp://127.0.0.1/")]
    public async Task IgnoresAnythingButAnHttpAddress(string value)
    {
        var options = new StartupOptionsParser().Parse(["--github-api", value]);

        await Assert.That(options).IsEqualTo(StartupOptions.Default);
    }

    [Test]
    public async Task IgnoresTheSwitchWithoutAValue()
    {
        var options = new StartupOptionsParser().Parse(["--github-api"]);

        await Assert.That(options).IsEqualTo(StartupOptions.Default);
    }
}