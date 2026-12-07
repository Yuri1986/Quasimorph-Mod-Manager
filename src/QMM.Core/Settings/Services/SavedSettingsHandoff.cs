using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// <see cref="ISavedSettingsHandoff" /> in one field. Singleton: the store and the reader share the offer. It needs
/// nothing, so the settings reader can take it while the configuration is built (before logging exists).
/// </summary>
public sealed class SavedSettingsHandoff : ISavedSettingsHandoff
{
    private SettingsFile? _saved;

    /// <inheritdoc />
    public void Offer(SettingsFile saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        Volatile.Write(ref _saved, saved);
    }

    /// <inheritdoc />
    public SettingsFile? Take() => Interlocked.Exchange(ref _saved, null);

    /// <inheritdoc />
    public void Withdraw() => Volatile.Write(ref _saved, null);
}