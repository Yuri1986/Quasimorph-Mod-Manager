namespace QMM.App.Threading.Abstractions;

/// <summary>
/// Passes each step on with the time since the work started, and passes the last step on again every second. Nothing
/// is passed on after <see cref="IDisposable.Dispose" />. Created by <see cref="IElapsedProgressFactory" />; the owner
/// disposes it.
/// </summary>
public interface IElapsedProgress : IProgress<string>, IDisposable
{
}