using QMM.App.Dialogs.Abstractions;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Models;
using QMM.App.Settings.ViewModels;
using QMM.App.Setup.Abstractions;

namespace QMM.App.Settings.Services;

/// <summary>
/// <see cref="ISettingsWindowOpener" /> that shows the Settings window as a modal dialog, then the first-run wizard when
/// the user asked for it. Only one Settings window is open at a time. Register it as a singleton (it remembers whether
/// the window is open).
/// </summary>
public sealed class SettingsWindowOpener(
    Func<SettingsWindowViewModel> createViewModel,
    IDialogService dialogs,
    IFirstRunWizardOpener wizard) : ISettingsWindowOpener
{
    private bool _isOpen;

    /// <inheritdoc />
    public event EventHandler? Closed;

    /// <inheritdoc />
    public async Task OpenAsync()
    {
        if (_isOpen)
        {
            return;
        }

        _isOpen = true;
        SettingsWindowResult result;
        try
        {
            result = await dialogs.ShowDialogAsync(createViewModel());
        }
        finally
        {
            _isOpen = false;
        }

        Closed?.Invoke(this, EventArgs.Empty);

        if (result == SettingsWindowResult.RunWizard)
        {
            await wizard.OpenAsync();
        }
    }
}