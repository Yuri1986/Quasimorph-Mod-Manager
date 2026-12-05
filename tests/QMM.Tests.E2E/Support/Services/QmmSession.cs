using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;
using OpenQA.Selenium.Interactions;

using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// One published QMM started through Appium with its own <c>--app-data</c> folder (ADR 0005), and the steps the flows
/// take on it: find by <c>AutomationId</c>, click, type, press keys, and wait for a condition. Waits poll instead of
/// using the driver's implicit wait, so a missing element fails with a message that names it and any dialog QMM shows.
/// Disposing ends the session and kills what QMM left running.
/// </summary>
public sealed partial class QmmSession : IDisposable
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    private readonly WindowsDriver _driver;
    private readonly string? _appDataFolder;

    public QmmSession(E2ESettings settings, string appDataFolder)
        : this(settings, WithDebugPort(settings, ["--app-data", appDataFolder]), appDataFolder)
    {
    }

    /// <summary>
    /// Starts QMM with <paramref name="arguments" /> (each one quoted), for example without <c>--app-data</c> when the
    /// copy under test must use its default <c>&lt;AppData&gt;</c> also after it restarts itself.
    /// </summary>
    /// <param name="settings">Where Appium and QMM are.</param>
    /// <param name="arguments">QMM's command line.</param>
    /// <param name="appDataFolder">The <c>&lt;AppData&gt;</c> folder QMM uses, whose log a timeout quotes, if known.</param>
    public QmmSession(E2ESettings settings, IReadOnlyList<string> arguments, string? appDataFolder = null)
    {
        _appDataFolder = appDataFolder;
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(arguments);

        var processName = Path.GetFileNameWithoutExtension(settings.AppPath);
        var runningBefore = ProcessIdsOf(processName);
        var options = new AppiumOptions
        {
            PlatformName = "Windows",
            AutomationName = settings.AutomationName,
            App = settings.AppPath,
        };
        // The WebView2 flows wait on the DevTools Protocol for a minute without driver commands; Appium's default of
        // 60 s would end the session (and QMM) meanwhile.
        options.AddAdditionalAppiumOption("newCommandTimeout", 600);
        options.AddAdditionalAppiumOption("appArguments", string.Join(' ', arguments.Select(argument => $"\"{argument}\"")));

        _driver = new WindowsDriver(settings.AppiumUrl, options, TimeSpan.FromMinutes(3));
        _driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
        FitOnScreen();
        ProcessIds = [.. ProcessIdsOf(processName).Except(runningBefore)];
    }

    /// <summary>
    /// Attaches to a QMM the test started itself (for example with its own environment, which Appium can't give an app
    /// it starts), through its main window's handle (<c>appTopLevelWindow</c>). Disposing kills that process.
    /// </summary>
    /// <param name="settings">Where Appium is.</param>
    /// <param name="process">The running QMM, whose main window is open.</param>
    /// <param name="appDataFolder">The <c>&lt;AppData&gt;</c> folder QMM uses, whose log a timeout quotes.</param>
    public QmmSession(E2ESettings settings, Process process, string? appDataFolder)
    {
        _appDataFolder = appDataFolder;
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(process);

        var options = new AppiumOptions { PlatformName = "Windows", AutomationName = settings.AutomationName };
        options.AddAdditionalAppiumOption("newCommandTimeout", 600);
        options.AddAdditionalAppiumOption("appTopLevelWindow", process.MainWindowHandle.ToInt64().ToString(CultureInfo.InvariantCulture));
        _driver = new WindowsDriver(settings.AppiumUrl, options, TimeSpan.FromMinutes(3));
        _driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
        FitOnScreen();
        ProcessIds = [process.Id];
    }

    // QMM's test-only switch that opens its WebView2's DevTools port for the WebView2 flows (QMM_E2E_WEBVIEW2_PORT).
    private static string[] WithDebugPort(E2ESettings settings, string[] arguments) =>
        settings?.WebView2Port is { } port ? [.. arguments, "--webview-debug-port", port] : arguments;

    /// <summary>
    /// The QMM processes this session started.
    /// </summary>
    public IReadOnlyList<int> ProcessIds { get; }

    /// <summary>
    /// Waits for the element with <paramref name="automationId" /> in any of QMM's windows.
    /// </summary>
    /// <exception cref="TimeoutException">When it doesn't appear in time.</exception>
    public async Task<AppiumElement> FindAsync(string automationId, TimeSpan? timeout = null)
    {
        AppiumElement? found = null;
        await WaitUntilAsync(() => (found = TryFind(automationId)) is not null, $"{automationId} to appear", timeout);
        return found!;
    }

    /// <summary>
    /// The element with <paramref name="automationId" />, or <see langword="null" /> when no window shows it now.
    /// </summary>
    public AppiumElement? TryFind(string automationId)
    {
        var inCurrentWindow = FindHere(automationId);
        if (inCurrentWindow is not null)
        {
            return inCurrentWindow;
        }

        // Owned windows (dialogs, the Workshop browser) are normally found from the main window; switch to each
        // top-level window in case one isn't.
        try
        {
            var current = _driver.CurrentWindowHandle;
            foreach (var handle in _driver.WindowHandles.Where(handle => handle != current))
            {
                _driver.SwitchTo().Window(handle);
                if (FindHere(automationId) is { } inOtherWindow)
                {
                    return inOtherWindow;
                }
            }
        }
        catch (WebDriverException)
        {
            // A window closed while switching; the next poll tries again.
        }

        return null;
    }

    /// <summary>
    /// Waits for the element and clicks it: through UI Automation's Invoke pattern where the element has one
    /// (buttons, menu items), otherwise with the mouse (list rows). On the CI runner mouse clicks on the redesigned
    /// window's buttons, its wizard and its flyout buttons had no effect, while Invoke doesn't depend on the pointer.
    /// </summary>
    public async Task ClickAsync(string automationId, TimeSpan? timeout = null) =>
        Click(await FindAsync(automationId, timeout));

    /// <summary>
    /// Clicks an element found before, the same way as <see cref="ClickAsync" />.
    /// </summary>
    public void Click(AppiumElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        try
        {
            _driver.ExecuteScript("windows: invoke", element);
        }
        catch (WebDriverException)
        {
            element.Click();
        }
    }

    /// <summary>
    /// Clicks the element <paramref name="fromLeft" /> pixels from its left edge, on its vertical centre, for example
    /// to select a library row without hitting its check box.
    /// </summary>
    public async Task ClickNearLeftEdgeAsync(string automationId, int fromLeft)
    {
        var element = await FindAsync(automationId);
        new Actions(_driver)
            .MoveToElement(element, (-element.Size.Width / 2) + fromLeft, 0)
            .Click()
            .Perform();
    }

    /// <summary>
    /// Selects a list item through UI Automation's SelectionItem pattern (<c>windows: select</c>, or
    /// <c>windows: addToSelection</c> with <paramref name="add" />), which doesn't depend on where the pointer lands:
    /// on the runner a click 90 pixels into a narrow item (Settings' Light segment) or some library rows selected nothing.
    /// </summary>
    /// <returns><see langword="false" /> when the item has no SelectionItem pattern or the driver lacks the command.</returns>
    public async Task<bool> TrySelectItemAsync(string automationId, bool add)
    {
        var element = await FindAsync(automationId);
        try
        {
            _driver.ExecuteScript(add ? "windows: addToSelection" : "windows: select", element);
            return true;
        }
        catch (WebDriverException)
        {
            return false;
        }
    }

    /// <summary>
    /// Ctrl+clicks <paramref name="fromLeft" /> pixels from the element's left edge, for example to add a list row to
    /// the selection.
    /// </summary>
    public async Task CtrlClickNearLeftEdgeAsync(string automationId, int fromLeft)
    {
        var element = await FindAsync(automationId);
        new Actions(_driver)
            .MoveToElement(element, (-element.Size.Width / 2) + fromLeft, 0)
            .KeyDown(Keys.Control)
            .Click()
            .KeyUp(Keys.Control)
            .Perform();
    }

    /// <summary>
    /// Double-clicks the element, for example a queue entry.
    /// </summary>
    public async Task DoubleClickAsync(string automationId)
    {
        var element = await FindAsync(automationId);
        try
        {
            // The driver's own gesture holds each press briefly, like a person; the W3C double-click action didn't
            // reach Avalonia's DoubleTapped on the CI runner.
            _driver.ExecuteScript("windows: click", new Dictionary<string, object>
            {
                ["elementId"] = element.Id,
                ["times"] = 2,
                ["durationMs"] = 50,
                ["interClickDelayMs"] = 100,
            });
        }
        catch (WebDriverException)
        {
            new Actions(_driver).DoubleClick(element).Perform();
        }
    }

    /// <summary>
    /// The text of a text block, or the value of a text box (UI Automation's Value pattern), or
    /// <see langword="null" /> when no window shows the element now.
    /// </summary>
    public string? TryReadText(string automationId)
    {
        try
        {
            return TryFind(automationId) is not { } element ? null : ReadValueOrText(element);
        }
        catch (WebDriverException)
        {
            return null;
        }
    }

    /// <summary>
    /// The texts of every element with <paramref name="automationId" /> in all of QMM's windows, for controls that
    /// exist more than once (the browser docked in the main window and the one a queue double-click opens).
    /// </summary>
    public IReadOnlyList<string> ReadTexts(string automationId)
    {
        var texts = new List<string>();
        try
        {
            foreach (var handle in _driver.WindowHandles)
            {
                _driver.SwitchTo().Window(handle);
                foreach (var element in _driver.FindElements(MobileBy.AccessibilityId(automationId)))
                {
                    texts.Add(ReadValueOrText(element));
                }
            }
        }
        catch (WebDriverException)
        {
            // A window closed meanwhile; the caller polls again.
        }

        return texts;
    }

    /// <summary>
    /// Closes the window with <paramref name="automationId" /> through UI Automation's Window pattern, like its title
    /// bar's close button.
    /// </summary>
    public async Task CloseWindowAsync(string automationId) =>
        _driver.ExecuteScript("windows: close", await FindAsync(automationId));

    /// <summary>
    /// Replaces the text of a text box.
    /// </summary>
    public async Task TypeAsync(string automationId, string text)
    {
        var element = await FindAsync(automationId);
        try
        {
            // UI Automation's Value pattern sets the text without needing the keyboard focus, which a mouse click
            // didn't give on the CI runner.
            _driver.ExecuteScript("windows: setValue", element, text);
        }
        catch (WebDriverException)
        {
            element.Click();
            element.Clear();
            element.SendKeys(text);
        }
    }

    /// <summary>
    /// Presses keys on whatever has the keyboard focus, for example <see cref="Keys.Enter" />.
    /// </summary>
    public void PressKeys(string keys) => new Actions(_driver).SendKeys(keys).Perform();

    /// <summary>
    /// Waits for <paramref name="condition" />. A timeout names <paramref name="description" /> and the message of any
    /// dialog QMM shows, which usually says what went wrong.
    /// </summary>
    /// <exception cref="TimeoutException">When the condition isn't met in time.</exception>
    public async Task WaitUntilAsync(Func<bool> condition, string description, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        var stopwatch = Stopwatch.StartNew();
        var limit = timeout ?? DefaultTimeout;
        while (!condition())
        {
            if (stopwatch.Elapsed > limit)
            {
                throw new TimeoutException($"Waited {limit.TotalSeconds:0} s for {description}.{FailureDetails()}");
            }

            await Task.Delay(PollInterval);
        }
    }

    /// <summary>
    /// What QMM shows now, for a failure message: the message of any dialog (it usually says what went wrong), the
    /// controls on screen with a screenshot, and the end of QMM's log when the session knows its app data folder.
    /// </summary>
    public string FailureDetails()
    {
        var dialog = OpenDialogMessage();
        return (dialog is null ? string.Empty : $" QMM shows a dialog: \"{dialog}\"")
            + $" {DescribeScreen()}"
            + new QmmLogReader(_appDataFolder).Tail();
    }

    /// <summary>
    /// The text of the message dialog QMM shows now, or <see langword="null" /> when none is open.
    /// </summary>
    public string? OpenDialogMessage()
    {
        try
        {
            return FindHere("Dialog.Message")?.Text;
        }
        catch (WebDriverException)
        {
            return null;
        }
    }

    /// <summary>
    /// Waits for every QMM process this session started to exit.
    /// </summary>
    /// <returns><see langword="false" /> when one is still running after <paramref name="timeout" />.</returns>
    public async Task<bool> WaitForExitAsync(TimeSpan timeout)
    {
        using var cancellation = new CancellationTokenSource(timeout);
        try
        {
            foreach (var id in ProcessIds)
            {
                using var process = TryGetProcess(id);
                if (process is not null)
                {
                    await process.WaitForExitAsync(cancellation.Token);
                }
            }

            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        try
        {
            _driver.Quit();
        }
        catch (WebDriverException)
        {
            // The app may already have gone, so ending the session can report that its window is missing.
        }

        foreach (var id in ProcessIds)
        {
            using var process = TryGetProcess(id);
            if (process is { HasExited: false })
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(TimeSpan.FromSeconds(10));
            }
        }
    }

    private static List<int> ProcessIdsOf(string processName) =>
        [.. Process.GetProcessesByName(processName).Select(process => process.Id)];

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

    // A text box's Text is its name; its content is the Value pattern's value (NovaWindows' getValue).
    private string ReadValueOrText(AppiumElement element)
    {
        try
        {
            if (_driver.ExecuteScript("windows: getValue", element) is string { Length: > 0 } value)
            {
                return value;
            }
        }
        catch (WebDriverException)
        {
            // No Value pattern: a text block.
        }

        return element.Text;
    }

    /// <summary>
    /// What QMM shows now, for a failure message: the AutomationIds of each window, and the screen as a PNG written to
    /// the test output between <c>QMM-SCREENSHOT</c> markers (base64), since CI artifacts aren't readable everywhere the
    /// logs are.
    /// </summary>
    public string DescribeScreen()
    {
        try
        {
            var png = _driver.GetScreenshot().AsBase64EncodedString;
            Console.WriteLine($"QMM-SCREENSHOT-BEGIN {png} QMM-SCREENSHOT-END");
        }
        catch (WebDriverException exception)
        {
            Console.WriteLine($"QMM-SCREENSHOT failed: {exception.Message}");
        }

        return $"Visible: {VisibleAutomationIds()}";
    }

    /// <summary>
    /// Moves QMM's window to the screen's top-left corner and shrinks it to the runner's 1024 x 768 screen (above the
    /// taskbar). Its default size (1280 x 800) left the queue column, the top bar's right end and the status bar off
    /// screen, where the mouse can't reach them. Maximize isn't used: NovaWindows fails it on Avalonia's window, and
    /// its attempt left the Start menu open over the flows.
    /// </summary>
    private void FitOnScreen()
    {
        try
        {
            var window = _driver.Manage().Window;
            window.Position = new System.Drawing.Point(0, 0);
            window.Size = new System.Drawing.Size(1024, 720);
        }
        catch (WebDriverException)
        {
            // A driver without window commands; the flows then need a screen large enough for the default size.
        }
    }

    /// <summary>
    /// The AutomationIds UI Automation exposes in each of QMM's windows now, so a timeout shows what the flow could
    /// have found instead (CI keeps no screenshots of the desktop).
    /// </summary>
    private string VisibleAutomationIds()
    {
        try
        {
            var windows = new List<string>();
            foreach (var handle in _driver.WindowHandles)
            {
                _driver.SwitchTo().Window(handle);
                var ids = AutomationIdPattern().Matches(_driver.PageSource)
                    .Select(match => match.Groups[1].Value)
                    .Where(id => id.Length > 0)
                    .Distinct(StringComparer.Ordinal);
                windows.Add($"[{string.Join(", ", ids)}]");
            }

            var window = _driver.Manage().Window;
            return $"{windows.Count} window(s), the last at {window.Position} size {window.Size}: {string.Join(" ", windows)}";
        }
        catch (WebDriverException exception)
        {
            return $"(page source failed: {exception.Message})";
        }
    }

    [GeneratedRegex("AutomationId=\"([^\"]*)\"", RegexOptions.CultureInvariant)]
    private static partial Regex AutomationIdPattern();

    private AppiumElement? FindHere(string automationId)
    {
        try
        {
            return _driver.FindElements(MobileBy.AccessibilityId(automationId)).FirstOrDefault();
        }
        catch (WebDriverException)
        {
            return null;
        }
    }
}