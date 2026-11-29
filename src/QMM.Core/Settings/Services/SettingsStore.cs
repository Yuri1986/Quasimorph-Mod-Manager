using Microsoft.Extensions.Configuration;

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
    private readonly SemaphoreSlim _lock = new(1, 1);

    public SettingsStore(IJsonFileStore<SettingsFile> store, IAppDataPaths paths, IConfigurationRoot configuration)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(configuration);
        _store = store;
        _paths = paths;
        _configuration = configuration;
    }

    /// <inheritdoc />
    public async Task<SettingsFile> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _store.LoadAsync(_paths.SettingsFile, cancellationToken) ?? new SettingsFile();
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

        await _lock.WaitAsync(cancellationToken);
        try
        {
            var current = await LoadAsync(cancellationToken);
            var changed = change(current)
                ?? throw new InvalidOperationException("The settings change returned no settings.");
            await _store.SaveAsync(_paths.SettingsFile, changed, cancellationToken);
            _configuration.Reload();
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _lock.Dispose();
}