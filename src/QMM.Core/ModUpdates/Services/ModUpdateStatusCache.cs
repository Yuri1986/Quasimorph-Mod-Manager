using System.Collections.Concurrent;

using QMM.Core.AppData.Abstractions;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;

namespace QMM.Core.ModUpdates.Services;

/// <summary>
/// <see cref="IModUpdateStatusCache" /> in a concurrent dictionary.
/// </summary>
public sealed class ModUpdateStatusCache : IModUpdateStatusCache
{
    private readonly ConcurrentDictionary<string, RemoteModVersion> _versions;

    public ModUpdateStatusCache(IAppDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        _versions = new ConcurrentDictionary<string, RemoteModVersion>(StringComparer.FromComparison(location.PathComparison));
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public RemoteModVersion? Get(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        return _versions.GetValueOrDefault(folder);
    }

    /// <inheritdoc />
    public void Apply(ModUpdateCheckResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        foreach (var (folder, version) in result.Versions)
        {
            _versions[folder] = version;
        }

        foreach (var folder in result.Checked.Where(folder => !result.Versions.ContainsKey(folder)))
        {
            _versions.TryRemove(folder, out _);
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Remove(string folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        if (_versions.TryRemove(folder, out _))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}