using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.Services;

/// <summary>
/// <see cref="IFormFolderCreator" /> through <see cref="IMissingFolderCreator" />.
/// </summary>
public sealed class FormFolderCreator : IFormFolderCreator
{
    private readonly IMissingFolderCreator _creator;
    private readonly IDialogService _dialogs;
    private readonly ILogger<FormFolderCreator> _logger;

    public FormFolderCreator(IMissingFolderCreator creator, IDialogService dialogs, ILogger<FormFolderCreator> logger)
    {
        ArgumentNullException.ThrowIfNull(creator);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _creator = creator;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task CreateAsync(QmmSettings draft, FolderSettingViewModel folder)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(folder);

        try
        {
            var result = _creator.CreateFolder(draft, folder.Key);
            if (!result.IsValid)
            {
                await _dialogs.ShowErrorAsync("Can't create the folder", result.Reason ?? folder.DisplayName);
            }
            else if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Created the {Setting} folder", folder.DisplayName);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The form calls this from the button's event, where an exception would go unhandled (review PA-A3).
            // Logged only: the failure may be the dialog itself, so no second dialog is tried. A cancellation is passed on,
            // never turned into a logged failure.
            _logger.LogError(exception, "Creating the {Setting} folder failed", folder.DisplayName);
        }
    }
}