using QMM.Tests.E2E.Support.Abstractions;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Steps several shared scenarios take on QMM's screens, written once over <see cref="IQmmDriver" />.
/// </summary>
public sealed class QmmScreens
{
    private readonly IQmmDriver _qmm;

    private const int MaxDialogButtons = 4;

    private static readonly TimeSpan LibraryTimeout = TimeSpan.FromSeconds(60);

    public QmmScreens(IQmmDriver qmm)
    {
        _qmm = qmm;
    }

    /// <summary>
    /// Waits until the Active list's header counts <paramref name="activeCount" /> mods, so the startup scan is done and
    /// doesn't replace a row the scenario selects next.
    /// </summary>
    public Task WaitForLibraryAsync(int activeCount)
    {
        return _qmm.WaitUntilAsync(
            async () => (await _qmm.ReadTextAsync("Library.Active.Summary", LibraryTimeout)).StartsWith($"{activeCount} loaded", StringComparison.Ordinal),
            $"the library to list {activeCount} active mods",
            LibraryTimeout);
    }

    /// <summary>
    /// Waits until the Inactive list's header counts <paramref name="inactiveCount" /> mods (new mods start there).
    /// </summary>
    public Task WaitForInactiveAsync(int inactiveCount)
    {
        return _qmm.WaitUntilAsync(
            async () => (await _qmm.ReadTextAsync("Library.Inactive.Summary", LibraryTimeout)).StartsWith($"{inactiveCount} installed", StringComparison.Ordinal),
            $"the library to list {inactiveCount} inactive mods",
            LibraryTimeout);
    }

    /// <summary>
    /// From the wizard's "Find your game" step, with its folders filled in: types <paramref name="steamCmdFolder" /> on
    /// the SteamCMD step, steps past "Pick a look", and finishes on "Ready". UI Automation and AT-SPI expose only the
    /// current step, so the steps are taken one by one.
    /// </summary>
    public async Task FinishWizardFromGameStepAsync(string steamCmdFolder)
    {
        await _qmm.ClickAsync("Wizard.Next");
        await _qmm.TypeAsync("Setting.SteamCmdFolder.Text", steamCmdFolder);
        await _qmm.ClickAsync("Wizard.Next");
        await _qmm.ClickAsync("Wizard.Next");
        await _qmm.WaitUntilAsync(() => _qmm.IsEnabledAsync("Wizard.Finish"), "Finish to be enabled by the folders");
        await _qmm.ClickAsync("Wizard.Finish");
        await _qmm.WaitGoneAsync("FirstRunWizard");
    }

    /// <summary>
    /// Waits for a QMM dialog whose message contains <paramref name="text" /> and returns the whole message.
    /// </summary>
    public async Task<string> WaitForDialogAsync(string text, TimeSpan? timeout = null)
    {
        string? message = null;
        await _qmm.WaitUntilAsync(
            async () => (message = await _qmm.DialogMessageAsync())?.Contains(text, StringComparison.Ordinal) == true,
            $"a dialog that says \"{text}\"",
            timeout);
        return message!;
    }

    /// <summary>
    /// Clicks the open dialog's button labelled <paramref name="label" /> and waits for the dialog to close.
    /// </summary>
    public async Task AnswerDialogAsync(string label)
    {
        string? button = null;
        await _qmm.WaitUntilAsync(
            async () =>
            {
                for (var index = 1; index <= MaxDialogButtons; index++)
                {
                    var id = $"Dialog.Button{index}";
                    if (await _qmm.ExistsAsync(id) && await _qmm.ReadTextAsync(id) == label)
                    {
                        button = id;
                        return true;
                    }
                }

                return false;
            },
            $"the dialog's \"{label}\" button");
        await _qmm.ClickAsync(button!);
        await _qmm.WaitGoneAsync("Dialog.Message");
    }

    /// <summary>
    /// Waits until the status bar's Save reads <paramref name="text" />: "Apply to game (n)" with n staged changes, "Applied"
    /// without.
    /// </summary>
    public Task WaitForSaveTextAsync(string text) =>
        _qmm.WaitUntilAsync(async () => await _qmm.ReadTextAsync("StatusBar.Save.Text") == text, $"Save to read \"{text}\"");

    /// <summary>
    /// Saves the staged load order with the status bar's Save and waits until it reads "Applied".
    /// </summary>
    public async Task SaveAsync()
    {
        await _qmm.ClickAsync("StatusBar.Save");
        await WaitForSaveTextAsync("Applied");
    }

    /// <summary>
    /// Add mod → From archive, and picks <paramref name="archive" /> in the system's file dialog.
    /// </summary>
    public async Task ImportArchiveAsync(string archive)
    {
        await _qmm.ClickAsync("TopBar.AddMod");
        await _qmm.ClickAsync("TopBar.AddMod.FromArchive");
        await _qmm.ChooseFileAsync(archive);
    }

    /// <summary>
    /// Opens the top bar's More ▾ and clicks one of its items, for example <c>More.CleanUpModList</c>.
    /// </summary>
    public async Task ClickMoreAsync(string item)
    {
        await _qmm.ClickAsync("TopBar.More");
        await _qmm.ClickAsync(item);
    }

    /// <summary>
    /// Opens the top bar's Mod list ▾ and clicks one of its items, for example <c>ModList.SaveAs</c>.
    /// </summary>
    public async Task ClickModListMenuAsync(string item)
    {
        await _qmm.ClickAsync("TopBar.ModList");
        await _qmm.ClickAsync(item);
    }

    /// <summary>
    /// Add mod → Workshop or GitHub link or ID..., types <paramref name="line" /> and adds it to the queue.
    /// </summary>
    public async Task AddToQueueAsync(string line)
    {
        await _qmm.ClickAsync("TopBar.AddMod");
        await _qmm.ClickAsync("TopBar.AddMod.ById");
        await _qmm.TypeAsync("AddById.Input", line);
        await _qmm.WaitUntilAsync(() => _qmm.IsEnabledAsync("AddById.Add"), "Add to queue to accept the line");
        await _qmm.ClickAsync("AddById.Add");
    }

    /// <summary>
    /// Waits until the queue can run, then clicks Download and install.
    /// </summary>
    public async Task DownloadQueueAsync()
    {
        await _qmm.WaitUntilAsync(() => _qmm.IsEnabledAsync("Queue.Download"), "Download and install to be enabled");
        await _qmm.ClickAsync("Queue.Download");
    }

    /// <summary>
    /// More → Exit, and waits for QMM to close, so the scenario can start it again.
    /// </summary>
    public async Task ExitAsync()
    {
        await ClickMoreAsync("More.Exit");
        await _qmm.WaitUntilAsync(() => _qmm.WaitForExitAsync(TimeSpan.FromSeconds(1)), "QMM to exit");
    }

    /// <summary>
    /// Selects a library row and removes the mod through the details panel's Remove, confirming the question.
    /// </summary>
    public async Task RemoveAsync(string folder)
    {
        await _qmm.SelectRowAsync($"Library.Mod.{folder}", LibraryTimeout);
        await _qmm.ClickAsync("Details.Remove");
        await _qmm.WaitUntilAsync(
            async () => await _qmm.ReadTextAsync("Dialog.Button1") == "Remove",
            "the confirmation's Remove button");
        await _qmm.ClickAsync("Dialog.Button1");
    }
}