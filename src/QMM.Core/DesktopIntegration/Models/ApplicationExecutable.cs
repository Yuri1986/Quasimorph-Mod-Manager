namespace QMM.Core.DesktopIntegration.Models;

/// <summary>
/// The running QMM executable (<c>Environment.ProcessPath</c>). Inside an AppImage it is a temporary path, so the
/// AppImage file itself (<c>$APPIMAGE</c>) is used instead where it is known.
/// </summary>
public sealed record ApplicationExecutable(string Path);