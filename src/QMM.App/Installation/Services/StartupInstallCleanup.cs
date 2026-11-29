using System.IO.Abstractions;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using QMM.App.Installation.Abstractions;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Installation.Services;

/// <summary>
/// <see cref="IStartupInstallCleanup" /> on <see cref="IInstallLeftoverCleaner" /> and the mods folder setting.
/// </summary>
public sealed class StartupInstallCleanup(
    IOptionsMonitor<QmmSettings> settings,
    IModsFolderResolver modsFolderResolver,
    IFileSystem fileSystem,
    IInstallLeftoverCleaner cleaner,
    ILogger<StartupInstallCleanup> logger) : IStartupInstallCleanup
{
    /// <inheritdoc />
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var modsFolder = modsFolderResolver.Resolve(settings.CurrentValue);
            if (string.IsNullOrWhiteSpace(modsFolder)
                || !fileSystem.Path.IsPathFullyQualified(modsFolder)
                || !fileSystem.Directory.Exists(modsFolder))
            {
                return;
            }

            await cleaner.CleanAsync(modsFolder, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // The app is closing.
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Couldn't clean up install leftovers at startup");
        }
    }
}