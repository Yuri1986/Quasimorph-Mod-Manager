using Microsoft.Extensions.Logging;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="IModPinning" /> on <see cref="IModStateStore" />: reads the mod's entry again and stores it with
/// <see cref="GitHubModSource.Pinned" /> changed; everything else in the entry stays as it was.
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
    public async Task<GitHubModSource?> PinAsync(string folder, CancellationToken cancellationToken = default)
    {
        var source = await SetPinnedAsync(folder, PinChange.Pin, cancellationToken).ConfigureAwait(false);
        if (source is not null && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Pinned {ModFolder} to release {Tag} of {Repository}", folder, source.Tag, source.FullName);
        }

        return source;
    }

    /// <inheritdoc />
    public async Task<GitHubModSource?> UnpinAsync(string folder, CancellationToken cancellationToken = default)
    {
        var source = await SetPinnedAsync(folder, PinChange.Unpin, cancellationToken).ConfigureAwait(false);
        if (source is not null && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Unpinned {ModFolder}; updates follow new releases of {Repository}", folder, source.FullName);
        }

        return source;
    }

    private async Task<GitHubModSource?> SetPinnedAsync(string folder, PinChange change, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        var entries = await _stateStore.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!entries.TryGetValue(folder, out var entry) || entry.Source is not GitHubModSource source)
        {
            _logger.LogWarning("Can't change the pin of {ModFolder}: state.json records no GitHub mod there", folder);
            return null;
        }

        var changed = source with { Pinned = change == PinChange.Pin };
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