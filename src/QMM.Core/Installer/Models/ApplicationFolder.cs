namespace QMM.Core.Installer.Models;

/// <summary>
/// The folder the running QMM executable was started from (<c>AppContext.BaseDirectory</c>). In a Velopack layout it
/// is <c>&lt;install folder&gt;/current</c>.
/// </summary>
public sealed record ApplicationFolder(string Path);