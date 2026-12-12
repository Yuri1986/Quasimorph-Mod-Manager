using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.ModLists.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.App.ModLists.Services;

/// <summary>
/// <see cref="IModListSaveReporter" /> that shows a failed save in an error dialog. Holds no state.
/// </summary>
public sealed class ModListSaveReporter : IModListSaveReporter
{
    private readonly IDialogService _dialogs;
    private readonly ILogger<ModListSaveReporter> _logger;

    public ModListSaveReporter(IDialogService dialogs, ILogger<ModListSaveReporter> logger)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> TrySaveAsync(Func<Task> save)
    {
        try
        {
            await save();
            return true;
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't save the mod lists");
            await _dialogs.ShowErrorAsync("Can't save the mod lists", exception.Message);
            return false;
        }
    }
}