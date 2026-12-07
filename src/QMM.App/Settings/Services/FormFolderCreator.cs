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
}