using QMM.App.Dialogs.Abstractions;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Models;
using QMM.App.Settings.ViewModels;
using QMM.App.Setup.Abstractions;
using QMM.App.Threading.Abstractions;

namespace QMM.App.Settings.Services;

/// <summary>
/// <see cref="ISettingsWindowOpener" /> that shows the Settings window as a modal dialog, then the first-run wizard when
/// the user asked for it. Only one Settings window is open at a time. Register it as a singleton (it remembers whether
/// the window is open, through its own <see cref="IExclusiveGate" />).
/// </summary>
public sealed class SettingsWindowOpener : ISettingsWindowOpener
{
    private readonly Func<SettingsWindowViewModel> _createViewModel;
    private readonly IDialogService _dialogs;
    private readonly IFirstRunWizardOpener _wizard;
    private readonly IExclusiveGate _gate;

    public SettingsWindowOpener(
        Func<SettingsWindowViewModel> createViewModel,
        IDialogService dialogs,
        IFirstRunWizardOpener wizard,
        IExclusiveGate gate)
    {
        ArgumentNullException.ThrowIfNull(createViewModel);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(wizard);
        ArgumentNullException.ThrowIfNull(gate);
        _createViewModel = createViewModel;
        _dialogs = dialogs;
        _wizard = wizard;
        _gate = gate;
    }

    /// <inheritdoc />
    public event EventHandler? Closed;

    /// <inheritdoc />
    public async Task OpenAsync()
    {
        if (_gate.TryEnter() is not { } open)
        {
            return;
        }

        // The handle frees the gate even when the clean-up below throws, so Settings can always open again.
        SettingsWindowResult result;
        using (open)
        {
            SettingsWindowViewModel? viewModel = null;
            try
            {
                viewModel = _createViewModel();
                await viewModel.LoadAsync();
                result = await _dialogs.ShowDialogAsync(viewModel);
            }
            finally
            {
                // A SteamCMD download or check still running in the closed window is stopped, and the user is told,
                // before anything else happens (the wizard opening next, for example).
                if (viewModel is not null)
                {
                    try
                    {
                        await viewModel.OnWindowClosedAsync();
                    }
                    finally
                    {
                        // Removes the form's event handlers; it is not used again.
                        viewModel.Dispose();
                    }
                }
            }
        }

        Closed?.Invoke(this, EventArgs.Empty);

        if (result == SettingsWindowResult.RunWizard)
        {
            await _wizard.OpenAsync();
        }
    }
}