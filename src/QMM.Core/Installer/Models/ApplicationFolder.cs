using IOPath = System.IO.Path;

namespace QMM.Core.Installer.Models;

/// <summary>
/// The folder the running QMM executable was started from (<c>AppContext.BaseDirectory</c>). In a Velopack layout it
/// is <c>&lt;install folder&gt;/current</c>.
/// </summary>
public sealed record ApplicationFolder(string Path)
{
    /// <summary>
    /// <see cref="Path" /> as a full path without a trailing separator.
    /// </summary>
    public string FullPath => IOPath.TrimEndingDirectorySeparator(IOPath.GetFullPath(Path));

    /// <summary>
    /// The folder above <see cref="FullPath" />: the install folder in a Velopack layout, or <see langword="null" />
    /// when the executable runs from a root folder.
    /// </summary>
    public string? InstallRoot => IOPath.GetDirectoryName(FullPath);
}