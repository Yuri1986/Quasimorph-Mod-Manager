namespace QMM.Tests.E2E.Support.Abstractions;

/// <summary>
/// One running QMM driven through the operating system's accessibility API: UI Automation through Appium and the
/// NovaWindows driver on Windows (ADR 0005), AT-SPI2 on Linux (ADR 0010). Both find controls by their
/// <c>AutomationProperties.AutomationId</c>, so the shared scenarios are written once against this interface. Waits
/// poll; a timeout names what was awaited, the dialog QMM shows, the controls on screen and the end of QMM's log.
/// Disposing stops QMM.
/// </summary>
public interface IQmmDriver : IDisposable
{
    /// <summary>
    /// The folder QMM was started with as <c>--app-data</c>.
    /// </summary>
    string AppDataFolder { get; }

    /// <summary>
    /// Waits until a window of QMM shows the element.
    /// </summary>
    /// <exception cref="TimeoutException">When it doesn't appear in time.</exception>
    Task WaitForAsync(string automationId, TimeSpan? timeout = null);

    /// <summary>
    /// Whether a window of QMM shows the element now.
    /// </summary>
    Task<bool> ExistsAsync(string automationId);

    /// <summary>
    /// Waits until no window of QMM shows the element.
    /// </summary>
    /// <exception cref="TimeoutException">When it is still there after the timeout.</exception>
    Task WaitGoneAsync(string automationId, TimeSpan? timeout = null);

    /// <summary>
    /// Waits for a button or menu item and presses it.
    /// </summary>
    Task ClickAsync(string automationId, TimeSpan? timeout = null);

    /// <summary>
    /// Waits for a list row (a library mod or a queue entry) and selects it, without toggling anything inside it.
    /// </summary>
    Task SelectRowAsync(string automationId, TimeSpan? timeout = null);

    /// <summary>
    /// Adds a list row to the list's selection, as Ctrl+click does, keeping the rows already selected.
    /// </summary>
    Task AddRowToSelectionAsync(string automationId, TimeSpan? timeout = null);

    /// <summary>
    /// Waits for a text box and replaces its text.
    /// </summary>
    Task TypeAsync(string automationId, string text, TimeSpan? timeout = null);

    /// <summary>
    /// Waits for a text box and presses Enter in it, for example in the Workshop browser's address bar.
    /// </summary>
    Task PressEnterAsync(string automationId, TimeSpan? timeout = null);

    /// <summary>
    /// Waits for the element and reads its text: a text box's content, or a text block's or button's text.
    /// </summary>
    Task<string> ReadTextAsync(string automationId, TimeSpan? timeout = null);

    /// <summary>
    /// The texts of every element with <paramref name="automationId" /> shown now (an item template repeats one
    /// AutomationId); empty when there is none.
    /// </summary>
    Task<IReadOnlyList<string>> ReadTextsAsync(string automationId);

    /// <summary>
    /// Waits for the element and tells whether it is enabled.
    /// </summary>
    Task<bool> IsEnabledAsync(string automationId, TimeSpan? timeout = null);

    /// <summary>
    /// The text of the message dialog QMM shows now, or <see langword="null" /> when none is open.
    /// </summary>
    Task<string?> DialogMessageAsync();

    /// <summary>
    /// Waits for <paramref name="condition" />.
    /// </summary>
    /// <exception cref="TimeoutException">When it isn't met in time; the message names
    /// <paramref name="description" /> and what QMM shows.</exception>
    Task WaitUntilAsync(Func<Task<bool>> condition, string description, TimeSpan? timeout = null);

    /// <summary>
    /// Answers the open-file dialog QMM shows (the system's: the common dialog on Windows, GTK's on Linux) with
    /// <paramref name="path" />, as a person would type it.
    /// </summary>
    Task ChooseFileAsync(string path);

    /// <summary>
    /// Waits for QMM to exit.
    /// </summary>
    /// <returns><see langword="false" /> when it still runs after <paramref name="timeout" />.</returns>
    Task<bool> WaitForExitAsync(TimeSpan timeout);
}