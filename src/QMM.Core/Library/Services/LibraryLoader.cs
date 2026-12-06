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
public sealed class LibraryLoader : ILibraryLoader
{
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IModsFolderResolver _modsFolderResolver;
    private readonly IModScanner _scanner;
    private readonly IModPrefsStore _modPrefs;
    private readonly IModProblemDetector _problemDetector;
    private readonly ILogger<LibraryLoader> _logger;

    public LibraryLoader(
        IOptionsMonitor<QmmSettings> settings,
        IModsFolderResolver modsFolderResolver,
        IModScanner scanner,
        IModPrefsStore modPrefs,
        IModProblemDetector problemDetector,
        ILogger<LibraryLoader> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(modsFolderResolver);
        ArgumentNullException.ThrowIfNull(scanner);
        ArgumentNullException.ThrowIfNull(modPrefs);
        ArgumentNullException.ThrowIfNull(problemDetector);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _modsFolderResolver = modsFolderResolver;
        _scanner = scanner;
        _modPrefs = modPrefs;
        _problemDetector = problemDetector;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<LibrarySnapshot> LoadAsync(CancellationToken cancellationToken = default)
    {
        var modsFolder = _modsFolderResolver.Resolve(_settings.CurrentValue);
        if (modsFolder is null)
        {
            return LibrarySnapshot.Empty;
        }

        var mods = await _scanner.ScanAsync(modsFolder, cancellationToken).ConfigureAwait(false);
        var loadOrder = await LoadOrderAsync(cancellationToken).ConfigureAwait(false);
        return new LibrarySnapshot(mods, loadOrder, _problemDetector.Detect(mods, loadOrder));
    }

    // An unreadable modprefs.json doesn't stop the scan: the list shows without enabled state and load positions.
    private async Task<ModLoadOrder?> LoadOrderAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _modPrefs.LoadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ModPrefsUnreadableException exception)
        {
            _logger.LogWarning(exception, "Couldn't read the load order from {ModPrefsPath}", exception.Path);
            return null;
        }
    }
}