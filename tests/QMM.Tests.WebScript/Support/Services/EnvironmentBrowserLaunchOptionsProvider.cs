using Microsoft.Playwright;

using QMM.Tests.WebScript.Support.Abstractions;

namespace QMM.Tests.WebScript.Support.Services;

/// <summary>
/// Launch options for the WebScript tests. <c>QMM_CHROMIUM_EXECUTABLE</c> lets a machine without Playwright's own
/// browser download point the tests at an existing Chromium build; CI uses Playwright's downloaded browsers.
/// </summary>
public sealed class EnvironmentBrowserLaunchOptionsProvider : IBrowserLaunchOptionsProvider
{
    /// <inheritdoc />
    public BrowserTypeLaunchOptions Create() =>
        new()
        {
            ExecutablePath = Environment.GetEnvironmentVariable("QMM_CHROMIUM_EXECUTABLE") is { Length: > 0 } path
                ? path
                : null,
        };
}