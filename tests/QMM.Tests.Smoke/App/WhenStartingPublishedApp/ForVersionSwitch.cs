using QMM.Tests.Smoke.Support.Services;

namespace QMM.Tests.Smoke.App.WhenStartingPublishedApp;

[ClassDataSource<PublishedApp>(Shared = SharedType.PerAssembly)]
public class ForVersionSwitch
{
    private readonly PublishedApp _app;

    public ForVersionSwitch(PublishedApp app)
    {
        _app = app;
    }

    [Test]
    public async Task PrintsTheInformationalVersion()
    {
        var result = await _app.RunAsync(["--version"], TimeSpan.FromMinutes(2));

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.StandardOutput.Trim()).Matches(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.\-]+)?$");
    }
}