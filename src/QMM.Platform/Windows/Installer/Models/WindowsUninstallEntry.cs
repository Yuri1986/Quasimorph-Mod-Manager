namespace QMM.Platform.Windows.Installer.Models;

/// <summary>
/// Where QMM's Windows installer (ADR 0014) keeps its per-user uninstall entry.
/// </summary>
public static class WindowsUninstallEntry
{
    /// <summary>
    /// The installer's uninstall entry below <c>HKEY_CURRENT_USER</c> (Inno Setup appends <c>_is1</c> to the AppId).
    /// </summary>
    public const string Key =
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{6F0B2D4E-3C1A-4E8B-9D57-2A41C8E0B913}_is1";
}