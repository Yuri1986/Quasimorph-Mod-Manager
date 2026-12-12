using Microsoft.Extensions.Logging;

using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Abstractions;
using QMM.Core.LoadOrder.Models;
using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.ModPrefs.Models;

namespace QMM.Core.LoadOrder.Services;

/// <summary>
/// <see cref="ILoadOrderService" />: each edit runs inside <see cref="IModPrefsStore.UpdateAsync" />, and the order it
/// produced is returned.
/// </summary>
public sealed class LoadOrderService : ILoadOrderService
{
    private readonly IModPrefsStore _modPrefs;
    private readonly ILoadOrderEditor _editor;
    private readonly ILogger<LoadOrderService> _logger;

    /// <summary>Creates the service.</summary>
    public LoadOrderService(IModPrefsStore modPrefs, ILoadOrderEditor editor, ILogger<LoadOrderService> logger)
    {
        ArgumentNullException.ThrowIfNull(modPrefs);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(logger);
        _modPrefs = modPrefs;
        _editor = editor;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<CleanUpResult> CleanUpAsync(IReadOnlyList<InstalledMod> mods, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mods);

        var installed = new HashSet<string>(mods.Select(mod => mod.UniqueModName).OfType<string>(), StringComparer.Ordinal);
        IReadOnlyList<string> removed = [];
        var update = await _modPrefs.UpdateAsync(
            current =>
            {
                removed = [.. current.Order.Concat(current.Disabled).Where(name => !installed.Contains(name)).Distinct(StringComparer.Ordinal)];
                return _editor.CleanUp(current, installed);
            },
            cancellationToken).ConfigureAwait(false);

        if (!update.IsConfigured)
        {
            return new CleanUpResult(null, []);
        }

        if (removed.Count > 0 && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Cleaned up the mod list: removed {RemovedCount} entries for mods that aren't installed ({Removed})",
                removed.Count,
                string.Join(", ", removed));
        }

        return new CleanUpResult(update.Result, removed);
    }

    /// <inheritdoc />
    public async Task<ModLoadOrder?> SaveAsync(ModLoadOrder loadOrder, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(loadOrder);

        var update = await _modPrefs.UpdateAsync(_ => loadOrder, cancellationToken).ConfigureAwait(false);
        if (update is { Outcome: ModPrefsUpdateOutcome.Changed, Result: { } saved } && _logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation(
                "Saved the load order: {Order} (disabled: {Disabled})",
                string.Join(", ", saved.Order),
                string.Join(", ", saved.Disabled));
        }

        return update.Result;
    }
}