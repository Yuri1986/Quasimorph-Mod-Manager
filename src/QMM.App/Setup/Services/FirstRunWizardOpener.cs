using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Setup.Abstractions;
using QMM.App.Setup.ViewModels;
using QMM.App.Theme.Abstractions;
using QMM.App.Threading.Abstractions;

namespace QMM.App.Setup.Services;

/// <summary>
/// <see cref="IFirstRunWizardOpener" /> that shows the wizard as a modal dialog. Only one wizard is open at a time.
/// Register it as a singleton (it remembers whether the wizard is open, through its own <see cref="IExclusiveGate" />).
/// After the wizard closes it ends the look preview, so a look that was not saved goes away, and when it was finished
/// runs the <see cref="IFirstRunWizardFollowUp" /> before it completes.
/// </summary>
public sealed class FirstRunWizardOpener : IFirstRunWizardOpener
{
    private readonly Func<FirstRunWizardViewModel> _createViewModel;
    private readonly IDialogService _dialogs;
    private readonly IAppearanceSync _appearance;
    private readonly IFirstRunWizardFollowUp _followUp;
    private readonly IExclusiveGate _gate;
    private readonly ILogger<FirstRunWizardOpener> _logger;

    public FirstRunWizardOpener(
        Func<FirstRunWizardViewModel> createViewModel,
        IDialogService dialogs,
        IAppearanceSync appearance,
        IFirstRunWizardFollowUp followUp,
        IExclusiveGate gate,
        ILogger<FirstRunWizardOpener> logger)
    {
        ArgumentNullException.ThrowIfNull(createViewModel);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(appearance);
        ArgumentNullException.ThrowIfNull(followUp);
        ArgumentNullException.ThrowIfNull(gate);
        ArgumentNullException.ThrowIfNull(logger);
        _createViewModel = createViewModel;
        _dialogs = dialogs;
        _appearance = appearance;
        _followUp = followUp;
        _gate = gate;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task OpenAsync(CancellationToken cancellationToken = default)
    {
        if (_gate.TryEnter() is not { } open)
        {
            return;
        }

        // The handle frees the gate even when the clean-up below throws, so the wizard can always open again.
        var finished = false;
        using (open)
        {
            FirstRunWizardViewModel? wizard = null;
            try
            {
                wizard = _createViewModel();
                await wizard.DetectAsync(cancellationToken);
                finished = await _dialogs.ShowDialogAsync(wizard);
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("First-run wizard closed: {Outcome}", finished ? "finished" : "skipped");
                }
            }
            finally
            {
                // The look step previews without saving; show the saved look again (unchanged when it was saved).
                // First, so the unsaved look doesn't stay on screen while a stopped SteamCMD run is awaited below.
                _appearance.EndPreview();

                // A SteamCMD download or check stopped by the close is reported before anything else happens.
                if (wizard is not null)
                {
                    try
                    {
                        await wizard.OnWindowClosedAsync();
                    }
                    finally
                    {
                        // Removes the form's event handlers; it is not used again.
                        wizard.Dispose();
                    }
                }
            }
        }

        // Awaited, so the startup sequence goes on to the update checks only after the library has scanned.
        if (finished)
        {
            await _followUp.RunAsync(cancellationToken);
        }
    }
}