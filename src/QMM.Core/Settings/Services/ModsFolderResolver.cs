using System.IO.Abstractions;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// <see cref="IModsFolderResolver" /> on <see cref="IFileSystem" />.
/// </summary>
public sealed class ModsFolderResolver : IModsFolderResolver
{
    private const string ModsFolderName = "mods";

    private readonly IFileSystem _fileSystem;

    public ModsFolderResolver(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public string? Resolve(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!string.IsNullOrWhiteSpace(settings.ModsFolder))
        {
            return settings.ModsFolder;
        }

        var gameFolder = settings.GameFolder;
        if (string.IsNullOrWhiteSpace(gameFolder))
        {
            return null;
        }

        var exact = _fileSystem.Path.Combine(gameFolder, ModsFolderName);
        return !_fileSystem.Path.IsPathFullyQualified(gameFolder)
            || _fileSystem.Directory.Exists(exact)
            || !_fileSystem.Directory.Exists(gameFolder)
            ? exact
            : FindIgnoringCase(gameFolder) ?? exact;
    }

    /// <inheritdoc />
    public string ResolveExisting(QmmSettings settings)
    {
        var modsFolder = Resolve(settings);
        return string.IsNullOrWhiteSpace(modsFolder) || !_fileSystem.Directory.Exists(modsFolder)
            ? throw new DirectoryNotFoundException($"The mods folder {modsFolder} doesn't exist.")
            : modsFolder;
    }

    // A game folder that can't be listed gives no match, so callers get the exact path and report it as missing.
    private string? FindIgnoringCase(string gameFolder)
    {
        try
        {
            return _fileSystem.Directory.EnumerateDirectories(gameFolder)
                .FirstOrDefault(folder => string.Equals(
                    _fileSystem.Path.GetFileName(folder),
                    ModsFolderName,
                    StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}