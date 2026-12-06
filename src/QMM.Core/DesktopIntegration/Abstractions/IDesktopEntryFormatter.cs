namespace QMM.Core.DesktopIntegration.Abstractions;

/// <summary>
/// Writes and reads QMM's freedesktop.org desktop entry.
/// </summary>
public interface IDesktopEntryFormatter
{
    /// <summary>
    /// Returns the entry for <paramref name="executable" />, with the themed icon when <paramref name="hasIcon" />.
    /// </summary>
    string Format(string executable, bool hasIcon);

    /// <summary>
    /// Returns the <c>Exec=</c> value in <paramref name="entry" />, or <see langword="null" /> when it has none.
    /// </summary>
    string? ReadExec(string entry);

    /// <summary>
    /// Quotes a path for <c>Exec=</c>.
    /// </summary>
    string QuoteExec(string path);
}