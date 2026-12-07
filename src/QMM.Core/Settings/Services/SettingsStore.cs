using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Settings.Services;

/// <summary>
/// <see cref="ISettingsStore" /> through <see cref="IJsonFileStore{T}" />. Singleton: it serializes updates with a
/// lock it owns.
/// </summary>
public sealed class SettingsStore : ISettingsStore, IDisposable
{
    private readonly IJsonFileStore<SettingsFile> _store;
    private readonly IAppDataPaths _paths;
    private readonly IConfigurationRoot _configuration;
    private readonly ISavedSettingsHandoff _handoff;
    private readonly ILogger<SettingsStore> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public SettingsStore(
        IJsonFileStore<SettingsFile> store,
        IAppDataPaths paths,
        IConfigurationRoot configuration,
        ISavedSettingsHandoff handoff,
        ILogger<SettingsStore> logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(handoff);
        ArgumentNullException.ThrowIfNull(logger);
        _store = store;
        _paths = paths;
        _configuration = configuration;
        _handoff = handoff;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<SettingsFile> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _store.LoadAsync(_paths.SettingsFile, cancellationToken).ConfigureAwait(false) ?? new SettingsFile();
        }
        catch (JsonFileCorruptException)
        {
            // The store has moved the file aside; starting over from an empty file is the spec's fallback.
            return new SettingsFile();
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Func<SettingsFile, SettingsFile> change, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var current = await LoadAsync(cancellationToken).ConfigureAwait(false);
            var changed = change(current)
                ?? throw new InvalidOperationException("The settings change returned no settings.");
            await _store.SaveAsync(_paths.SettingsFile, changed, cancellationToken).ConfigureAwait(false);
            // The reload takes the content just written instead of reading the file a second time.
            _handoff.Offer(changed);
            try
            {
                _configuration.Reload();
            }
            catch (Exception exception)
            {
                // The file is saved; a failed reload (or a throwing options listener it runs) must not make the save
                // look failed. The new values apply at the next reload or start.
                _logger.LogError(exception, "Settings were saved to {SettingsFile}, but applying them failed", _paths.SettingsFile);
            }
            finally
            {
                // Taken by the reload's read; still there only when the reload failed before reading.
                _handoff.Withdraw();
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _lock.Dispose();
}