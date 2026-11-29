using System.Diagnostics;

using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;

using QMM.Tests.E2E.Support.Models;

using TUnit.Core.Enums;

namespace QMM.Tests.E2E.Shell.WhenClickingExitInFileMenu;

/// <summary>
/// The F23 spike (ADR 0005): Appium starts the published QMM, finds File and File → Exit by their
/// <c>AutomationId</c>, clicks them, and the app exits. Runs nightly on Windows only. Configured by the environment
/// variables the nightly E2E job sets: <c>QMM_E2E_APP</c> (required), <c>QMM_E2E_APPIUM_URL</c> (default
/// <c>http://127.0.0.1:4723</c>) and <c>QMM_E2E_AUTOMATION_NAME</c> (default <c>NovaWindows</c>).
/// </summary>
public class ShouldExitTheApp
{
    private const string DefaultAppiumUrl = "http://127.0.0.1:4723";
    private const string DefaultAutomationName = "NovaWindows";
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(30);

    [Test]
    [Explicit]
    [Category("E2E")]
    [RunOn(OS.Windows)]
    public async Task FoundByAutomationId()
    {
        var settings = ReadSettings();
        var processName = Path.GetFileNameWithoutExtension(settings.AppPath);
        var runningBefore = ProcessIds(processName);
        var appData = Directory.CreateTempSubdirectory("qmm-e2e-appdata-");

        var options = new AppiumOptions
        {
            PlatformName = "Windows",
            AutomationName = settings.AutomationName,
            App = settings.AppPath,
        };
        options.AddAdditionalAppiumOption("appArguments", $"--app-data \"{appData.FullName}\"");

        var driver = new WindowsDriver(settings.AppiumUrl, options, TimeSpan.FromMinutes(3));
        var started = ProcessIds(processName).Except(runningBefore).ToList();
        try
        {
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(15);

            // A fresh app data folder has no settings.json, so the first-run wizard opens first (F08).
            driver.FindElement(MobileBy.AccessibilityId("Wizard.Skip")).Click();
            driver.FindElement(MobileBy.AccessibilityId("Menu.File")).Click();
            driver.FindElement(MobileBy.AccessibilityId("Menu.File.Exit")).Click();

            await Assert.That(started).IsNotEmpty();
            await Assert.That(await AllExitedAsync(started)).IsTrue().Because("File → Exit should close QMM");
        }
        finally
        {
            QuitQuietly(driver);
            KillLeftovers(started);
            appData.Delete(recursive: true);
        }
    }

    private static E2ESettings ReadSettings()
    {
        var app = Environment.GetEnvironmentVariable("QMM_E2E_APP");
        if (string.IsNullOrWhiteSpace(app) || !File.Exists(app))
        {
            throw new InvalidOperationException(
                "Set QMM_E2E_APP to the published QMM executable (see the E2E job in .github/workflows/nightly.yml).");
        }

        var url = Environment.GetEnvironmentVariable("QMM_E2E_APPIUM_URL") is { Length: > 0 } configuredUrl
            ? configuredUrl
            : DefaultAppiumUrl;
        var automationName = Environment.GetEnvironmentVariable("QMM_E2E_AUTOMATION_NAME") is { Length: > 0 } name
            ? name
            : DefaultAutomationName;

        return new E2ESettings(Path.GetFullPath(app), new Uri(url), automationName);
    }

    private static List<int> ProcessIds(string processName) =>
        [.. Process.GetProcessesByName(processName).Select(process => process.Id)];

    private static async Task<bool> AllExitedAsync(IEnumerable<int> processIds)
    {
        using var timeout = new CancellationTokenSource(ExitTimeout);
        try
        {
            foreach (var id in processIds)
            {
                using var process = TryGetProcess(id);
                if (process is not null)
                {
                    await process.WaitForExitAsync(timeout.Token);
                }
            }

            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private static void KillLeftovers(IEnumerable<int> processIds)
    {
        foreach (var id in processIds)
        {
            using var process = TryGetProcess(id);
            if (process is { HasExited: false })
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    // The app has already gone when the test passes, so ending the session may report that its window is missing.
    private static void QuitQuietly(WindowsDriver driver)
    {
        try
        {
            driver.Quit();
        }
        catch (OpenQA.Selenium.WebDriverException)
        {
        }
    }

    private static Process? TryGetProcess(int id)
    {
        try
        {
            return Process.GetProcessById(id);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}