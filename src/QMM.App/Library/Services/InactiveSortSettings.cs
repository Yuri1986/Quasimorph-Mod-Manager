using Microsoft.Extensions.Logging;

using QMM.App.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Exceptions;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IInactiveSortSettings" /> over the settings store. Holds no state, so it is transient.
/// </summary>
public sealed class InactiveSortSettings : IInactiveSortSettings
{
    private readonly ISettingsStore _settings;
    private readonly ILogger<InactiveSortSettings> _logger;

    public InactiveSortSettings(ISettingsStore settings, ILogger<InactiveSortSettings> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModSortOrder?> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var saved = (await _settings.LoadAsync(cancellationToken)).InactiveSort;
            return new ModSortOrder(saved?.Key ?? ModSortOrder.Default.Key, saved?.Direction ?? ModSortOrder.Default.Direction);
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't read the saved order of the Inactive list; sorting by name");
            return null;
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(ModSortOrder order)
    {
        ArgumentNullException.ThrowIfNull(order);
        try
        {
            await _settings.UpdateAsync(file => file with { InactiveSort = new InactiveListSort { Key = order.Key, Direction = order.Direction } });
        }
        catch (Exception exception) when (exception is JsonFileException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't save the order of the Inactive list");
        }
    }
}