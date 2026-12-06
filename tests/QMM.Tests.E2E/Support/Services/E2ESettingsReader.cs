using QMM.Core.Host.Abstractions;
using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Reads where the Appium server and the published QMM are from the environment variables the nightly E2E job sets:
/// <c>QMM_E2E_APP</c> (required), <c>QMM_E2E_APPIUM_URL</c> (default <c>http://127.0.0.1:4723</c>) and
/// <c>QMM_E2E_AUTOMATION_NAME</c> (default <c>NovaWindows</c>, ADR 0005).
/// </summary>
public sealed class E2ESettingsReader
{
    private const string DefaultAppiumUrl = "http://127.0.0.1:4723";
    private const string DefaultAutomationName = "NovaWindows";

    private readonly ISystemEnvironment _environment;

    public E2ESettingsReader(ISystemEnvironment environment)
    {
        _environment = environment;
    }

    /// <summary>
    /// Reads the settings.
    /// </summary>
    /// <exception cref="InvalidOperationException">When <c>QMM_E2E_APP</c> isn't an existing file.</exception>
    public E2ESettings Read()
    {
        var app = _environment.GetEnvironmentVariable("QMM_E2E_APP");
        if (string.IsNullOrWhiteSpace(app) || !File.Exists(app))
        {
            throw new InvalidOperationException(
                "Set QMM_E2E_APP to the published QMM executable (see .github/workflows/e2e.yml).");
        }

        var url = _environment.GetEnvironmentVariable("QMM_E2E_APPIUM_URL") is { Length: > 0 } configuredUrl
            ? configuredUrl
            : DefaultAppiumUrl;
        var automationName = _environment.GetEnvironmentVariable("QMM_E2E_AUTOMATION_NAME") is { Length: > 0 } name
            ? name
            : DefaultAutomationName;

        var webView2Port = _environment.GetEnvironmentVariable("QMM_E2E_WEBVIEW2_PORT") is { Length: > 0 } port ? port : null;

        return new E2ESettings(Path.GetFullPath(app), new Uri(url), automationName, webView2Port);
    }
}