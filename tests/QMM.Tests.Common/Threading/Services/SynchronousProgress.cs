namespace QMM.Tests.Common.Threading.Services;

/// <summary>
/// <see cref="IProgress{T}" /> that hands each report to its action at once, on the reporting thread (unlike
/// <see cref="Progress{T}" />, which posts it), so a test sees every report when the work returns.
/// </summary>
/// <typeparam name="T">The type of the reports.</typeparam>
public sealed class SynchronousProgress<T> : IProgress<T>
{
    private readonly Action<T> _report;

    public SynchronousProgress(Action<T> report)
    {
        ArgumentNullException.ThrowIfNull(report);
        _report = report;
    }

    /// <inheritdoc />
    public void Report(T value) => _report(value);
}