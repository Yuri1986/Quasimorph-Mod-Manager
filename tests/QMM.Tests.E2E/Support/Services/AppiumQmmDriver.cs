using System.Diagnostics;

using OpenQA.Selenium;

using QMM.Tests.E2E.Support.Abstractions;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// <see cref="IQmmDriver" /> on Windows: a <see cref="QmmSession" /> (Appium with the NovaWindows driver, ADR 0005).
/// Buttons are pressed through UI Automation's Invoke pattern and text is set and read through its Value pattern,
/// because mouse clicks and the keyboard focus were unreliable on the CI runner.
/// </summary>
public sealed class AppiumQmmDriver(QmmSession session, string appDataFolder) : IQmmDriver
{
    // The common file dialog's file name box and its Open button (Win32 control IDs, the same in every Windows version).
    private const string FileNameBox = "1148";
    private const string OpenButton = "1";

    // Past a library row's drag handle, position and source icon, inside its title.
    private const int RowTitleOffset = 90;

    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    private readonly QmmSession _session = session;

    public string AppDataFolder { get; } = appDataFolder;

    /// <summary>
    /// The handle of QMM's main window, for example to drop a file on it with <see cref="ShellFileDrag" />.
    /// </summary>
    public nint MainWindowHandle => Process.GetProcessById(_session.ProcessIds[0]).MainWindowHandle;

    public async Task WaitForAsync(string automationId, TimeSpan? timeout = null) =>
        await _session.FindAsync(automationId, timeout);

    public Task<bool> ExistsAsync(string automationId) => Task.FromResult(_session.TryFind(automationId) is not null);

    public Task WaitGoneAsync(string automationId, TimeSpan? timeout = null) =>
        _session.WaitUntilAsync(() => _session.TryFind(automationId) is null, $"{automationId} to go away", timeout);

    public Task ClickAsync(string automationId, TimeSpan? timeout = null) => _session.ClickAsync(automationId, timeout);

    public async Task SelectRowAsync(string automationId, TimeSpan? timeout = null)
    {
        await _session.FindAsync(automationId, timeout);
        if (!await _session.TrySelectItemAsync(automationId, add: false))
        {
            await _session.ClickNearLeftEdgeAsync(automationId, RowTitleOffset);
        }
    }

    public async Task AddRowToSelectionAsync(string automationId, TimeSpan? timeout = null)
    {
        await _session.FindAsync(automationId, timeout);
        if (!await _session.TrySelectItemAsync(automationId, add: true))
        {
            await _session.CtrlClickNearLeftEdgeAsync(automationId, RowTitleOffset);
        }
    }

    public async Task TypeAsync(string automationId, string text, TimeSpan? timeout = null)
    {
        await _session.FindAsync(automationId, timeout);
        await _session.TypeAsync(automationId, text);
    }

    public async Task PressEnterAsync(string automationId, TimeSpan? timeout = null)
    {
        _session.Click(await _session.FindAsync(automationId, timeout));
        _session.PressKeys(Keys.Enter);
    }

    public async Task<string> ReadTextAsync(string automationId, TimeSpan? timeout = null)
    {
        await _session.FindAsync(automationId, timeout);
        return _session.TryReadText(automationId) ?? string.Empty;
    }

    public Task<IReadOnlyList<string>> ReadTextsAsync(string automationId) => Task.FromResult(_session.ReadTexts(automationId));

    public async Task<bool> IsEnabledAsync(string automationId, TimeSpan? timeout = null) =>
        (await _session.FindAsync(automationId, timeout)).Enabled;

    // Searches every window: after the system's file dialog the session may still point at that closed window.
    public Task<string?> DialogMessageAsync() => Task.FromResult(_session.TryReadText("Dialog.Message"));

    public async Task WaitUntilAsync(Func<Task<bool>> condition, string description, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        var stopwatch = Stopwatch.StartNew();
        var limit = timeout ?? DefaultTimeout;
        while (!await condition())
        {
            if (stopwatch.Elapsed > limit)
            {
                throw new TimeoutException($"Waited {limit.TotalSeconds:0} s for {description}.{_session.FailureDetails()}");
            }

            await Task.Delay(PollInterval);
        }
    }

    public async Task ChooseFileAsync(string path)
    {
        await _session.FindAsync(FileNameBox, TimeSpan.FromSeconds(30));
        await _session.TypeAsync(FileNameBox, path);
        await _session.ClickAsync(OpenButton);
        await WaitGoneAsync(FileNameBox);
    }

    public Task<bool> WaitForExitAsync(TimeSpan timeout) => _session.WaitForExitAsync(timeout);

    public void Dispose() => _session.Dispose();
}