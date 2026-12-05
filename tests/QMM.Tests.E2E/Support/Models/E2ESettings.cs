namespace QMM.Tests.E2E.Support.Models;

/// <summary>
/// Where the E2E tests find the Appium server and the published QMM.
/// </summary>
/// <param name="AppPath">Full path of the published QMM executable.</param>
/// <param name="AppiumUrl">The Appium server.</param>
/// <param name="AutomationName">The Appium driver, for example <c>NovaWindows</c> (ADR 0005).</param>
/// <param name="WebView2Port"></param>
public sealed record E2ESettings(string AppPath, Uri AppiumUrl, string AutomationName, string? WebView2Port = null);