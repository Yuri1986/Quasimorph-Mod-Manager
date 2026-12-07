namespace QMM.App.Threading.Abstractions;

/// <summary>
/// Lets one run of something through at a time, for example one Settings window or one QMM update check: a second
/// request while the first is still running is turned away. Used on the UI thread; each owner has its own gate.
/// </summary>
public interface IExclusiveGate
{
    /// <summary>
    /// Takes the gate.
    /// </summary>
    /// <returns>A handle that frees the gate when disposed (disposing it again does nothing), or
    /// <see langword="null" /> when another run holds the gate.</returns>
    IDisposable? TryEnter();
}