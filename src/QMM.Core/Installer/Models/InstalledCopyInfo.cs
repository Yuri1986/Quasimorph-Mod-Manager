namespace QMM.Core.Installer.Models;

/// <summary>
/// The entry QMM's installer wrote for the running copy: the folder it installed into.
/// </summary>
/// <param name="InstallLocation">The install folder (<c>InstallLocation</c>).</param>
public sealed record InstalledCopyInfo(string InstallLocation);