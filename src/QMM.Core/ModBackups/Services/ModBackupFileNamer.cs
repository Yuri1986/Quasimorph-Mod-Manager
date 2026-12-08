using System.Globalization;
using System.IO.Abstractions;

using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModBackups.Abstractions;
using QMM.Core.Storage.Abstractions;
using QMM.Core.Time.Abstractions;

namespace QMM.Core.ModBackups.Services;

/// <summary>
/// <see cref="IModBackupFileNamer" />: the folder name made safe by <see cref="IFolderNameSanitizer" /> (Windows'
/// rules on every OS, so a backup can be copied anywhere), the UTC date, and a free name from
/// <see cref="IFreePathFinder" />.
/// </summary>
public sealed class ModBackupFileNamer : IModBackupFileNamer
{
    private const string Extension = ".zip";

    private readonly IFileSystem _fileSystem;
    private readonly IFolderNameSanitizer _sanitizer;
    private readonly IFreePathFinder _freePaths;
    private readonly IClock _clock;

    public ModBackupFileNamer(
        IFileSystem fileSystem,
        IFolderNameSanitizer sanitizer,
        IFreePathFinder freePaths,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(sanitizer);
        ArgumentNullException.ThrowIfNull(freePaths);
        ArgumentNullException.ThrowIfNull(clock);
        _fileSystem = fileSystem;
        _sanitizer = sanitizer;
        _freePaths = freePaths;
        _clock = clock;
    }

    /// <inheritdoc />
    public string DefaultName(InstalledMod mod) => Stem(mod) + Extension;

    /// <inheritdoc />
    public string FreePath(string folder, InstalledMod mod)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        var stem = Stem(mod);
        return _freePaths.Find(attempt => _fileSystem.Path.Combine(
            folder,
            attempt == 0
                ? stem + Extension
                : string.Create(CultureInfo.InvariantCulture, $"{stem} ({attempt + 1}){Extension}")));
    }

    private string Stem(InstalledMod mod)
    {
        ArgumentNullException.ThrowIfNull(mod);
        var name = _sanitizer.Sanitize(mod.Folder);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{(string.IsNullOrWhiteSpace(name) ? "mod" : name)} backup {_clock.UtcNow:yyyy-MM-dd}");
    }
}