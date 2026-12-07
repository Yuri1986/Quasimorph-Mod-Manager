using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// Hands the content the settings store just wrote to the settings file reader, so the configuration reload that
/// follows a save needs no file access. One hand-off at a time: the next read takes it.
/// </summary>
public interface ISavedSettingsHandoff
{
    /// <summary>
    /// Offers <paramref name="saved" /> to the next <see cref="Take" />. The store calls it right after it wrote it.
    /// </summary>
    void Offer(SettingsFile saved);

    /// <summary>
    /// Takes the offered content, or returns <see langword="null" /> when nothing is offered. Each offer is taken once.
    /// </summary>
    SettingsFile? Take();

    /// <summary>
    /// Drops an offer no <see cref="Take" /> has taken, so a reload that failed before reading can't make a later
    /// reload return it.
    /// </summary>
    void Withdraw();
}