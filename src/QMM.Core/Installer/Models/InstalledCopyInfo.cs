namespace QMM.Core.Installer.Models;

/// <summary>
/// The entry QMM's installer wrote for the running copy: the folder it installed into and its uninstaller.
/// </summary>
/// <param name="InstallLocation">The install folder (<c>InstallLocation</c>).</param>
/// <param name="UninstallerPath">The uninstaller (<c>UninstallString</c> without quotes), or <see langword="null" />
/// when the entry names none.</param>
public sealed record InstalledCopyInfo(string InstallLocation, string? UninstallerPath);