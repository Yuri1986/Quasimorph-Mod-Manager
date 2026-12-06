using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Setup.Abstractions;
using QMM.App.Setup.ViewModels;
using QMM.App.Theme.Abstractions;

namespace QMM.App.Setup.Services;

/// <summary>
/// <see cref="IFirstRunWizardOpener" /> that shows the wizard as a modal dialog. Only one wizard is open at a time.
/// Register it as a singleton (it remembers whether the wizard is open). After the wizard closes it ends the look
/// preview, so a look that was not saved goes away, and raises <see cref="Finished" /> when it was finished.
/// </summary>
public sealed class FirstRunWizardOpener : IFirstRunWizardOpener
{
    private bool _isOpen;

    private readonly Func<FirstRunWizardViewModel> _createViewModel;
    private readonly IDialogService _dialogs;
    private readonly IAppearanceSync _appearance;
    private readonly ILogger<FirstRunWizardOpener> _logger;

    public FirstRunWizardOpener(
        Func<FirstRunWizardViewModel> createViewModel,
        IDialogService dialogs,
        IAppearanceSync appearance,
        ILogger<FirstRunWizardOpener> logger)
    {
        ArgumentNullException.ThrowIfNull(createViewModel);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(appearance);
        ArgumentNullException.ThrowIfNull(logger);
        _createViewModel = createViewModel;
        _dialogs = dialogs;
        _appearance = appearance;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? Finished;

    /// <inheritdoc />
    public async Task OpenAsync()
    {
        if (_isOpen)
        {
            return;
        }

        _isOpen = true;
        var finished = false;
        FirstRunWizardViewModel? wizard = null;
        try
        {
            wizard = _createViewModel();
            await wizard.DetectAsync();
            finished = await _dialogs.ShowDialogAsync(wizard);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("First-run wizard closed: {Outcome}", finished ? "finished" : "skipped");
            }
        }
        finally
        {
            wizard?.OnWindowClosed();

            // The look step previews without saving; show the saved look again (unchanged when it was saved).
            _appearance.EndPreview();
            _isOpen = false;
        }

        if (finished)
        {
            Finished?.Invoke(this, EventArgs.Empty);
        }
    }
}