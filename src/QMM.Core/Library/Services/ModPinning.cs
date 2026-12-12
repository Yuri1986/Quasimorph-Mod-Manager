using Microsoft.Extensions.Logging;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModPinning" /> on <see cref="IModStateStore" />: changes the pin of the mod's source
/// (<see cref="ModSource.AsPinned" />, <see cref="ModSource.AsUnpinned" />) in one
/// <see cref="IModStateStore.UpdateAsync" />; everything else in the entry stays as it was. The log line names what the
/// pin holds, which only the kind knows: a release of a repository or a copy of a Workshop item.
/// </summary>
public sealed class ModPinning : IModPinning
{
    private readonly IModStateStore _stateStore;
    private readonly ILogger<ModPinning> _logger;

    public ModPinning(IModStateStore stateStore, ILogger<ModPinning> logger)
    {
        ArgumentNullException.ThrowIfNull(stateStore);
        ArgumentNullException.ThrowIfNull(logger);
        _stateStore = stateStore;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModSource?> PinAsync(string folder, CancellationToken cancellationToken = default)
    {
        var source = await SetPinnedAsync(folder, PinChange.Pin, cancellationToken).ConfigureAwait(false);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            switch (source)
            {
                case GitHubModSource gitHub:
                    _logger.LogInformation("Pinned {ModFolder} to release {Tag} of {Repository}", folder, gitHub.Tag, gitHub.FullName);
                    break;
                case WorkshopModSource workshop:
                    _logger.LogInformation("Pinned {ModFolder} to its installed copy of Workshop item {WorkshopId}", folder, workshop.WorkshopId);
                    break;
            }
        }

        return source;
    }

    /// <inheritdoc />
    public async Task<ModSource?> UnpinAsync(string folder, CancellationToken cancellationToken = default)
    {
        var source = await SetPinnedAsync(folder, PinChange.Unpin, cancellationToken).ConfigureAwait(false);
        if (_logger.IsEnabled(LogLevel.Information))
        {
            switch (source)
            {
                case GitHubModSource gitHub:
                    _logger.LogInformation("Unpinned {ModFolder}; updates follow new releases of {Repository}", folder, gitHub.FullName);
                    break;
                case WorkshopModSource workshop:
                    _logger.LogInformation("Unpinned {ModFolder}; updates follow Workshop item {WorkshopId}", folder, workshop.WorkshopId);
                    break;
            }
        }

        return source;
    }

    private async Task<ModSource?> SetPinnedAsync(string folder, PinChange change, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        // The change runs under the store's lock, so an update of the same mod can't land between the read and the
        // write and be overwritten by the old entry. A source that can't be pinned gives no entry, so nothing changes.
        var stored = await _stateStore.UpdateAsync(
                folder,
                entry => (change == PinChange.Pin ? entry.Source.AsPinned() : entry.Source.AsUnpinned()) is { } source
                    ? entry with { Source = source }
                    : null,
                cancellationToken)
            .ConfigureAwait(false);
        if (stored is null)
        {
            _logger.LogWarning("Can't change the pin of {ModFolder}: state.json records no GitHub or Workshop mod there", folder);
            return null;
        }

        return stored.Source;
    }

    /// <summary>
    /// Which way <see cref="SetPinnedAsync" /> changes the pin.
    /// </summary>
    private enum PinChange
    {
        Pin,
        Unpin,
    }
}