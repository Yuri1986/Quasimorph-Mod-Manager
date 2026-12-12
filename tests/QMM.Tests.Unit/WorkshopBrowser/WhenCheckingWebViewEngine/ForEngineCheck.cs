using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.WorkshopBrowser.Models;
using QMM.App.WorkshopBrowser.Services;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Tests.Common.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenCheckingWebViewEngine;

/// <summary>
/// Spec "Required items and Linux": the check answers an installed engine as the probe found it, and turns a missing
/// one into the window's explanation with the running OS's hint.
/// </summary>
public class ForEngineCheck
{
    private const string Hint = "Install the fake engine.";

    private readonly FixedWebViewEngineProbe _probe = new();
    private readonly FakeLogger<WebViewEngineCheck> _logger = new();

    [Test]
    public async Task AnInstalledEngine_IsAnsweredAsFound_AndNothingIsLogged()
    {
        _probe.Status = new WebViewEngineAvailable("WebKitGtk 2.44.0");

        var status = CreateCheck().Check();

        await Assert.That(status).IsEqualTo(new WebViewEngineAvailable("WebKitGtk 2.44.0"));
        await Assert.That(_logger.Collector.GetSnapshot()).IsEmpty();
    }

    [Test]
    public async Task AMissingEngine_IsExplained_WithTheReasonTheHintAndTheAddByLinkMenu()
    {
        _probe.Status = new WebViewEngineUnavailable("WebKitGtk library is not installed.");

        var status = CreateCheck().Check();

        var explanation = await Assert.That(status).IsTypeOf<WebViewEngineMissing>();
        await Assert.That(explanation!.Explanation).Contains("(WebKitGtk library is not installed.)");
        await Assert.That(explanation.Explanation).Contains(Hint);
        await Assert.That(explanation.Explanation).EndsWith("Adding mods by link or ID keeps working (Add mod → Workshop or GitHub link or ID...).");
    }

    [Test]
    public async Task AMissingEngine_IsLoggedAsAWarningWithTheReason()
    {
        _probe.Status = new WebViewEngineUnavailable("missing");

        CreateCheck().Check();

        var warning = _logger.Collector.GetSnapshot().Single();
        await Assert.That(warning.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(warning.Message).IsEqualTo("The Workshop browser can't open: missing");
    }

    private WebViewEngineCheck CreateCheck() => new(_probe, new WebViewEnginePlatform(Hint), _logger);
}