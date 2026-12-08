using QMM.Core.Library.Models;

namespace QMM.Core.ModBackups.Abstractions;

/// <summary>
/// Names backup files: the mod's folder name and the date, made safe for every OS.
/// </summary>
public interface IModBackupFileNamer
{
    /// <summary>
    /// The default file name of <paramref name="mod" />'s backup: <c>"&lt;folder&gt; backup &lt;yyyy-MM-dd&gt;.zip"</c>
    /// (UTC date), with characters that Windows doesn't allow in a file name replaced.
    /// </summary>
    string DefaultName(InstalledMod mod);

    /// <summary>
    /// A path in <paramref name="folder" /> for <paramref name="mod" />'s backup that no file or folder uses yet: the
    /// default name, else <c>" (2)"</c>, <c>" (3)"</c>, ... before the extension.
    /// </summary>
    /// <param name="folder">The folder the backups go to.</param>
    /// <param name="mod">The mod.</param>
    string FreePath(string folder, InstalledMod mod);
}