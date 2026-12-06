using Microsoft.Playwright;

using QMM.Tests.WebScript.Support.Abstractions;

namespace QMM.Tests.WebScript.Support.Services;

/// <summary>
/// Launch options for the WebScript tests. <c>QMM_CHROMIUM_EXECUTABLE</c> lets a machine without Playwright's own
/// Chromium download point the Chromium tests at an existing build; CI uses Playwright's downloaded browsers. Other
/// browsers always use Playwright's own build.
/// </summary>
public sealed class EnvironmentBrowserLaunchOptionsProvider : IBrowserLaunchOptionsProvider
{
    private readonly string _browserName;

    /// <summary>Creates the service.</summary>
    /// <param name="browserName">The Playwright browser the options are for (<c>chromium</c> by default).</param>
    public EnvironmentBrowserLaunchOptionsProvider(string browserName = "chromium")
    {
        _browserName = browserName;
    }

    /// <inheritdoc />
    public BrowserTypeLaunchOptions Create() =>
        new()
        {
            ExecutablePath = _browserName == "chromium"
                && Environment.GetEnvironmentVariable("QMM_CHROMIUM_EXECUTABLE") is { Length: > 0 } path
                ? path
                : null,
        };
}