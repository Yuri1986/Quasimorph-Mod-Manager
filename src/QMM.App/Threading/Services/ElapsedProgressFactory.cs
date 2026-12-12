using QMM.App.Threading.Abstractions;

namespace QMM.App.Threading.Services;

/// <summary>
/// <see cref="IElapsedProgressFactory" /> on <see cref="TimeProvider" />. Holds nothing itself: transient.
/// </summary>
public sealed class ElapsedProgressFactory : IElapsedProgressFactory
{
    private readonly TimeProvider _time;

    public ElapsedProgressFactory(TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        _time = time;
    }

    /// <inheritdoc />
    public IElapsedProgress Start(IProgress<string> inner) => new ElapsedProgress(inner, _time);
}