using QMM.App.Threading.Abstractions;

namespace QMM.App.Threading.Services;

/// <summary>
/// <see cref="IProgress{T}" /> that hands every report to the UI thread through <see cref="IUiDispatcher" />, so a
/// view model can update bound properties from progress reported on a background thread.
/// </summary>
/// <typeparam name="T">The progress value.</typeparam>
public sealed class DispatchedProgress<T> : IProgress<T>
{
    private readonly IUiDispatcher _dispatcher;
    private readonly Action<T> _report;

    /// <summary>
    /// Creates the progress.
    /// </summary>
    /// <param name="dispatcher">Runs <paramref name="report" /> on the UI thread.</param>
    /// <param name="report">Shows one value; runs on the UI thread.</param>
    public DispatchedProgress(IUiDispatcher dispatcher, Action<T> report)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(report);
        _dispatcher = dispatcher;
        _report = report;
    }

    /// <inheritdoc />
    public void Report(T value) => _dispatcher.Post(() => _report(value));
}