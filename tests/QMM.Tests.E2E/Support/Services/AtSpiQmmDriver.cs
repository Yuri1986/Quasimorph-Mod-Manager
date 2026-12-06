using System.Diagnostics;

using QMM.Tests.E2E.Support.Abstractions;
using QMM.Tests.E2E.Support.Models;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// <see cref="IQmmDriver" /> on Linux: a published QMM process in a real X window (Xvfb), driven over the AT-SPI2
/// accessibility bus (<see cref="AtSpiDesktop" />, ADR 0010). Keys go through AT-SPI's XTest bridge to the window under
/// the pointer, so the driver points at a control before it presses keys in it. Disposing kills QMM and closes the bus
/// connection.
/// </summary>
public sealed class AtSpiQmmDriver : IQmmDriver
{
    // X key codes (evdev): Return, Control_L and L.
    private const int ReturnKey = 36;
    private const int ControlKey = 37;
    private const int LKey = 46;

    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan SettleTime = TimeSpan.FromSeconds(1);

    private readonly AtSpiDesktop _desktop;
    private readonly Process _process;

    public AtSpiQmmDriver(AtSpiDesktop desktop, Process process, string appDataFolder)
    {
        _desktop = desktop;
        _process = process;
        AppDataFolder = appDataFolder;
    }

    public string AppDataFolder { get; }

    public async Task WaitForAsync(string automationId, TimeSpan? timeout = null) =>
        await Find(automationId, timeout);

    public async Task<bool> ExistsAsync(string automationId) => await _desktop.TryFindAsync(automationId) is not null;

    public Task WaitGoneAsync(string automationId, TimeSpan? timeout = null) =>
        WaitUntilAsync(async () => !await ExistsAsync(automationId), $"{automationId} to go away", timeout);

    public async Task ClickAsync(string automationId, TimeSpan? timeout = null)
    {
        await Find(automationId, timeout);
        await _desktop.ClickAsync(automationId);
    }

    // A list item's AT-SPI action selects it.
    public Task SelectRowAsync(string automationId, TimeSpan? timeout = null) => ClickAsync(automationId, timeout);

    // Control held through the accessibility bus (XTest) while the pointer clicks the row.
    public async Task AddRowToSelectionAsync(string automationId, TimeSpan? timeout = null)
    {
        var row = await Find(automationId, timeout);
        await _desktop.ClickWithKeyHeldAsync(row, ControlKey);
    }

    public async Task TypeAsync(string automationId, string text, TimeSpan? timeout = null)
    {
        await Find(automationId, timeout);
        await _desktop.TypeAsync(automationId, text);
    }

    public async Task PressEnterAsync(string automationId, TimeSpan? timeout = null)
    {
        await _desktop.FocusAsync(await Find(automationId, timeout), click: true);
        await _desktop.PressKeysAsync(ReturnKey);
    }

    public async Task<string> ReadTextAsync(string automationId, TimeSpan? timeout = null)
    {
        await Find(automationId, timeout);
        return await _desktop.ReadTextAsync(automationId);
    }

    public Task<IReadOnlyList<string>> ReadTextsAsync(string automationId) => _desktop.ReadTextsAsync(automationId);

    public async Task<bool> IsEnabledAsync(string automationId, TimeSpan? timeout = null)
    {
        await Find(automationId, timeout);
        return await _desktop.IsEnabledAsync(automationId);
    }

    public async Task<string?> DialogMessageAsync()
    {
        try
        {
            return await _desktop.TryFindAsync("Dialog.Message") is null ? null : await _desktop.ReadTextAsync("Dialog.Message", TimeSpan.FromSeconds(2));
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    public async Task WaitUntilAsync(Func<Task<bool>> condition, string description, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        var stopwatch = Stopwatch.StartNew();
        var limit = timeout ?? DefaultTimeout;
        while (!await condition())
        {
            if (stopwatch.Elapsed > limit)
            {
                throw new TimeoutException($"Waited {limit.TotalSeconds:0} s for {description}.{await FailureDetailsAsync()}");
            }

            await Task.Delay(PollInterval);
        }
    }

    /// <summary>
    /// Answers GTK's file chooser, which QMM's own process or the desktop portal's shows: points at it, opens its
    /// location box with Ctrl+L (it is hidden until then), types the path into it and presses Enter, or Open when
    /// Enter didn't close it (GTK names the button "Select" when the portal shows the dialog).
    /// </summary>
    public async Task ChooseFileAsync(string path)
    {
        AtSpiElement? chooser = null;
        await WaitUntilAsync(
            async () => (chooser = await _desktop.TryFindByRoleAsync("file chooser", showingOnly: true)) is not null,
            "the file chooser to open");

        // GTK maps the dialog's window a moment after it exposes it.
        await Task.Delay(SettleTime);
        await _desktop.FocusAsync(chooser!);
        await _desktop.PressKeysAsync(ControlKey, LKey);

        AtSpiElement? location = null;
        await WaitUntilAsync(
            async () => (location = await _desktop.TryFindByRoleAsync("text", within: chooser, showingOnly: true)) is not null,
            "the file chooser's location box");

        // GTK fills the new box itself right after showing it; text set before that is lost.
        await Task.Delay(SettleTime);
        await _desktop.SetTextAsync(location!, path);
        await Task.Delay(SettleTime);

        // Enter in the location box takes GTK's default response (Open), as a person would; the keys still go to the
        // chooser under the pointer. The button is the fallback.
        await _desktop.PressKeysAsync(ReturnKey);
        await Task.Delay(SettleTime);
        if (await _desktop.TryFindByRoleAsync("file chooser", showingOnly: true) is not null)
        {
            await PressOpenButtonAsync(chooser!);
        }

        await WaitUntilAsync(
            async () => await _desktop.TryFindByRoleAsync("file chooser", showingOnly: true) is null,
            "the file chooser to close");
    }

    // The element found may be the chooser widget inside GTK's dialog, whose buttons sit beside it: search the dialog's
    // whole application (the portal's, or QMM's own when GTK runs in-process).
    private async Task PressOpenButtonAsync(AtSpiElement chooser)
    {
        var dialog = await _desktop.ApplicationOfAsync(chooser);
        foreach (var name in new[] { "Open", "Select", "_Open", "_Select" })
        {
            foreach (var root in new[] { chooser, dialog })
            {
                if (await _desktop.TryFindByRoleAsync("push button", name, root, showingOnly: true) is { } open)
                {
                    await _desktop.PressAsync(open);
                    return;
                }
            }
        }

        var buttons = await _desktop.NamesByRoleAsync("push button", dialog);
        throw new InvalidOperationException($"The file chooser didn't take Enter and has no Open button (buttons: {string.Join(", ", buttons)}).");
    }

    public async Task<bool> WaitForExitAsync(TimeSpan timeout)
    {
        using var cancellation = new CancellationTokenSource(timeout);
        try
        {
            await _process.WaitForExitAsync(cancellation.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (!_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            _process.WaitForExit(TimeSpan.FromSeconds(10));
        }

        _process.Dispose();
        _desktop.Dispose();
    }

    private async Task<AtSpiElement> Find(string automationId, TimeSpan? timeout)
    {
        try
        {
            return await _desktop.FindAsync(automationId, timeout ?? DefaultTimeout);
        }
        catch (TimeoutException exception)
        {
            throw new TimeoutException($"{exception.Message}{await FailureDetailsAsync()}", exception);
        }
    }

    private async Task<string> FailureDetailsAsync()
    {
        var dialog = await DialogMessageAsync();
        string visible;
        try
        {
            visible = string.Join(", ", await _desktop.AutomationIdsAsync());
        }
        catch (Tmds.DBus.Protocol.DBusExceptionBase exception)
        {
            visible = $"(unreadable: {exception.Message})";
        }

        return (dialog is null ? string.Empty : $" QMM shows a dialog: \"{dialog}\"")
            + $" Visible: [{visible}]"
            + (_process.HasExited ? $" QMM has exited with code {_process.ExitCode}." : string.Empty)
            + new QmmLogReader(AppDataFolder).Tail();
    }
}