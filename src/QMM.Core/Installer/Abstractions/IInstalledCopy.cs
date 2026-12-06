using QMM.Core.Installer.Models;

namespace QMM.Core.Installer.Abstractions;

/// <summary>
/// Finds the entry that QMM's Windows installer (ADR 0014) wrote, when it installed the running copy.
/// </summary>
public interface IInstalledCopy
{
    /// <summary>
    /// The entry, or <see langword="null" /> when there is none or it names another folder than the running copy's.
    /// </summary>
    InstalledCopyInfo? Find();
}