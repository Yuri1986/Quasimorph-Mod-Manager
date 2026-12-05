using QMM.Tests.E2E.Support.Abstractions;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Steps several shared scenarios take on QMM's screens, written once over <see cref="IQmmDriver" />.
/// </summary>
public sealed class QmmScreens(IQmmDriver qmm)
{
    private readonly IQmmDriver _qmm = qmm;

    private static readonly TimeSpan LibraryTimeout = TimeSpan.FromSeconds(60);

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