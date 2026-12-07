using System.IO.Abstractions;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.App.Installation.Abstractions;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Installation.Services;

/// <summary>
/// <see cref="IStartupInstallCleanup" /> on <see cref="IInstallLeftoverCleaner" /> and the mods folder setting. All of
/// its file work, the check that the mods folder exists included, runs on the thread pool, off the UI thread.
/// </summary>
public sealed class StartupInstallCleanup : IStartupInstallCleanup
{
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly IModsFolderResolver _modsFolderResolver;
    private readonly IFileSystem _fileSystem;
    private readonly IInstallLeftoverCleaner _cleaner;
    private readonly ILogger<StartupInstallCleanup> _logger;

    public StartupInstallCleanup(
        IOptionsMonitor<QmmSettings> settings,
        IModsFolderResolver modsFolderResolver,
        IFileSystem fileSystem,
        IInstallLeftoverCleaner cleaner,
        ILogger<StartupInstallCleanup> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(modsFolderResolver);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(cleaner);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _modsFolderResolver = modsFolderResolver;
        _fileSystem = fileSystem;
        _cleaner = cleaner;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task RunAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => CleanAsync(cancellationToken), cancellationToken);

    private async Task CleanAsync(CancellationToken cancellationToken)
    {
        try
        {
            var modsFolder = _modsFolderResolver.Resolve(_settings.CurrentValue);
            if (string.IsNullOrWhiteSpace(modsFolder)
                || !_fileSystem.Path.IsPathFullyQualified(modsFolder)
                || !_fileSystem.Directory.Exists(modsFolder))
            {
                return;
            }

            await _cleaner.CleanAsync(modsFolder, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't clean up install leftovers at startup");
        }
    }
}