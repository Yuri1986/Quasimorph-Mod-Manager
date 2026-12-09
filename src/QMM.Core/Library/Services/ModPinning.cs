using Microsoft.Extensions.Logging;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModPinning" /> on <see cref="IModStateStore" />: reads the mod's entry again and stores it with
/// <see cref="GitHubModSource.Pinned" /> or <see cref="WorkshopModSource.Pinned" /> changed; everything else in the
/// entry stays as it was.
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

        var pinned = change == PinChange.Pin;
        var entries = await _stateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        ModSource? changed = entries.TryGetValue(folder, out var entry)
            ? entry.Source switch
            {
                GitHubModSource gitHub => gitHub with { Pinned = pinned },
                WorkshopModSource workshop => workshop with { Pinned = pinned },
                _ => null,
            }
            : null;
        if (entry is null || changed is null)
        {
            _logger.LogWarning("Can't change the pin of {ModFolder}: state.json records no GitHub or Workshop mod there", folder);
            return null;
        }

        await _stateStore.SetAsync(entry with { Source = changed }, cancellationToken).ConfigureAwait(false);
        return changed;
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