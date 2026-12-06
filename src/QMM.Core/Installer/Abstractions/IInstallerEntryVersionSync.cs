namespace QMM.Core.Installer.Abstractions;

/// <summary>
/// Keeps the version that the system's list of installed apps shows for QMM in step with the running copy. QMM's
/// Windows installer (ADR 0014) writes that entry once; a self-update changes the version without the installer.
/// </summary>
public interface IInstallerEntryVersionSync
{
    /// <summary>
    /// Writes the running version into QMM's entry when the installer installed the running copy and the entry shows
    /// another version. Does nothing for any other copy, or on a system that keeps no such entry. Never throws.
    /// </summary>
    void Sync();
}