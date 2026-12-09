using QMM.App.Threading.Services;

namespace QMM.App.Threading.Abstractions;

/// <summary>
/// Creates an <see cref="ElapsedProgress" />, which adds the time since it started to each step it passes on. The
/// caller owns it and disposes it when the work ends.
/// </summary>
public interface IElapsedProgressFactory
{
    /// <summary>
    /// Starts the clock now.
    /// </summary>
    /// <param name="inner">Receives each step as "&lt;step&gt; · m:ss", once when the step changes and every second
    /// after that; usually a <see cref="DispatchedProgress{T}" />.</param>
    ElapsedProgress Start(IProgress<string> inner);
}