using QMM.Tests.WebScript.Support.Services;

using TUnit.Playwright;

namespace QMM.Tests.WebScript.WorkshopScript.WhenLoadingFixturePage;

public class ForEmptyPage : PageTest
{
    public ForEmptyPage()
        : base(new EnvironmentBrowserLaunchOptionsProvider().Create())
    {
    }

    [Test]
    public async Task ChromiumLoadsIt()
    {
        var fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "empty.html");

        await Page.GotoAsync(new Uri(fixture).AbsoluteUri);

        await Assert.That(await Page.TitleAsync()).IsEqualTo("QMM empty fixture");
        await Assert.That(await Page.Locator("body *").CountAsync()).IsEqualTo(0);
    }
}