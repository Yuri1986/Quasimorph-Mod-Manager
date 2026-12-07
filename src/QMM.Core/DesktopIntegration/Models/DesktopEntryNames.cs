namespace QMM.Core.DesktopIntegration.Models;

/// <summary>
/// The fixed names in QMM's freedesktop.org desktop entry, shared by the formatter and the Linux integration.
/// </summary>
public static class DesktopEntryNames
{
    /// <summary>
    /// The entry's file name, and the icon's name in the icon theme.
    /// </summary>
    public const string Id = "quasimorph-mod-manager";

    /// <summary>
    /// The key that marks an entry QMM wrote.
    /// </summary>
    public const string ManagedKey = "X-QMM-Managed";
}