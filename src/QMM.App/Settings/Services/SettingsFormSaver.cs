using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.App.Settings.Services;

/// <summary>
/// <see cref="ISettingsFormSaver" /> through the settings store.
/// </summary>
public sealed class SettingsFormSaver : ISettingsFormSaver
{
    private readonly ISettingsStore _store;
    private readonly IDialogService _dialogs;
    private readonly ILogger<SettingsFormSaver> _logger;

    public SettingsFormSaver(ISettingsStore store, IDialogService dialogs, ILogger<SettingsFormSaver> logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _store = store;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> SaveAsync(IReadOnlyList<SettingEditorViewModel> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        if (changed.Count == 0)
        {
            return true;
        }

        try
        {
            // The store runs the edit after its own awaits, possibly on a pool thread: read the editors here.
            var writes = changed.Select(editor => editor.CaptureWrite()).ToList();
            await _store.UpdateAsync(file => writes.Aggregate(file, (current, write) => write(current)));
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't save the settings");
            await _dialogs.ShowErrorAsync("Can't save the settings", exception.Message);
            return false;
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Saved settings: {Settings}",
                string.Join(", ", changed.Select(editor => editor.Key)));
        }

        return true;
    }
}