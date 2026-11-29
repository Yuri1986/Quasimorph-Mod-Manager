using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Library.Services;

/// <summary>
/// <see cref="ILibraryLoader" /> that resolves the mods folder from the current settings, scans it, reads the load
/// order from <c>modprefs.json</c> and runs the problem detector.
/// </summary>
public sealed class LibraryLoader(
    IOptionsMonitor<QmmSettings> settings,
    IModsFolderResolver modsFolderResolver,
    IModScanner scanner,
    IModPrefsStore modPrefs,
    IModProblemDetector problemDetector,
    ILogger<LibraryLoader> logger) : ILibraryLoader
{
    /// <inheritdoc />
    public async Task<LibrarySnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        var modsFolder = modsFolderResolver.Resolve(settings.CurrentValue);
        if (modsFolder is null)
        {
            return LibrarySnapshot.Empty;
        }

        var mods = await scanner.ScanAsync(modsFolder, cancellationToken);
        var loadOrder = await LoadOrderAsync(cancellationToken);
        return new LibrarySnapshot(mods, loadOrder, problemDetector.Detect(mods, loadOrder));
    }

    // An unreadable modprefs.json doesn't stop the scan: the list shows without enabled state and load positions.
    private async Task<ModLoadOrder?> LoadOrderAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await modPrefs.LoadAsync(cancellationToken);
        }
        catch (ModPrefsUnreadableException exception)
        {
            logger.LogWarning(exception, "Couldn't read the load order from {ModPrefsPath}", exception.Path);
            return null;
        }
    }
}