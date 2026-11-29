using Microsoft.Playwright;

namespace QMM.Tests.WebScript.Support.Abstractions;

/// <summary>
/// Supplies the browser launch options for the WebScript tests.
/// </summary>
public interface IBrowserLaunchOptionsProvider
{
    /// <summary>
    /// Creates the launch options.
    /// </summary>
    BrowserTypeLaunchOptions Create();
}