using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Setup.Abstractions;
using QMM.App.Setup.ViewModels;
using QMM.App.Theme.Abstractions;

namespace QMM.App.Setup.Services;

/// <summary>
/// <see cref="IFirstRunWizardOpener" /> that shows the wizard as a modal dialog. Only one wizard is open at a time.
/// Register it as a singleton (it remembers whether the wizard is open). After the wizard closes it ends the look
/// preview, so a look that was not saved goes away.
/// </summary>
public sealed class FirstRunWizardOpener(
    Func<FirstRunWizardViewModel> createViewModel,
    IDialogService dialogs,
    IAppearanceSync appearance,
    ILogger<FirstRunWizardOpener> logger) : IFirstRunWizardOpener
{
    private bool _isOpen;

    /// <inheritdoc />
    public async Task OpenAsync()
    {
        if (_isOpen)
        {
            return;
        }

        _isOpen = true;
        try
        {
            var wizard = createViewModel();
            await wizard.DetectAsync();
            var finished = await dialogs.ShowDialogAsync(wizard);
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("First-run wizard closed: {Outcome}", finished ? "finished" : "skipped");
            }
        }
        finally
        {
            // The look step previews without saving; show the saved look again (unchanged when it was saved).
            appearance.EndPreview();
            _isOpen = false;
        }
    }
}