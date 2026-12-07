namespace QMM.Core.ModPrefs.Abstractions;

/// <summary>
/// Backs up <c>modprefs.json</c> before QMM writes it.
/// </summary>
public interface IModPrefsBackup
{
    /// <summary>
    /// Copies the existing file at <paramref name="path" /> to <c>modprefs.json.qmm-&lt;yyyyMMdd-HHmmss&gt;.bak</c>
    /// (UTC; <c>_1</c>, <c>_2</c>, ... before <c>.bak</c> when that name is taken) in the same folder, then removes
    /// all but the newest backups. Backups that can't be listed or removed are logged and left.
    /// </summary>
    /// <exception cref="IOException">The copy failed.</exception>
    /// <exception cref="UnauthorizedAccessException">The copy isn't allowed.</exception>
    void Create(string path);
}