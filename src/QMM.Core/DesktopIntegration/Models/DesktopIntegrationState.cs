namespace QMM.Core.DesktopIntegration.Models;

/// <summary>
/// Which of QMM's own entries exist, or are wanted.
/// </summary>
/// <param name="MenuEntry">QMM in the system's application menu.</param>
/// <param name="DesktopShortcut">A QMM shortcut on the desktop.</param>
public sealed record DesktopIntegrationState(bool MenuEntry, bool DesktopShortcut)
{
    /// <summary>
    /// No entries.
    /// </summary>
    public static readonly DesktopIntegrationState None = new(false, false);

    /// <summary>
    /// What the first-run wizard proposes: the menu entry and the desktop shortcut, like the Windows installer's
    /// defaults (issue #129).
    /// </summary>
    public static readonly DesktopIntegrationState Proposed = new(true, true);
}