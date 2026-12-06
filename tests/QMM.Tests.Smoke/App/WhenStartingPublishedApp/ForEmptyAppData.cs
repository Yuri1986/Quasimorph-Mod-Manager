using QMM.Tests.Smoke.Support.Services;

namespace QMM.Tests.Smoke.App.WhenStartingPublishedApp;

[ClassDataSource<PublishedApp>(Shared = SharedType.PerAssembly)]
public class ForEmptyAppData
{
    private readonly PublishedApp _app;

    public ForEmptyAppData(PublishedApp app)
    {
        _app = app;
    }

    [Test]
    public async Task ShowsTheMainWindow_AndExitsCleanly()
    {
        var appData = Directory.CreateTempSubdirectory("qmm-smoke-appdata-");
        try
        {
            var result = await _app.RunAsync(
                ["--app-data", appData.FullName, "--exit-after-startup"],
                TimeSpan.FromMinutes(2));

            await Assert.That(result.ExitCode).IsEqualTo(0).Because(result.StandardError);
        }
        finally
        {
            appData.Delete(recursive: true);
        }
    }
}