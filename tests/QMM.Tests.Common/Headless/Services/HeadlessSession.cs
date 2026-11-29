using Avalonia.Headless;

using TUnit.Core.Interfaces;

namespace QMM.Tests.Common.Headless.Services;

/// <summary>
/// TUnit fixture around <see cref="HeadlessUnitTestSession" />. Share it once per assembly with
/// <c>[ClassDataSource&lt;HeadlessSession&gt;(Shared = SharedType.PerAssembly)]</c> and run every UI
/// interaction through <see cref="Dispatch(Action)" />, which executes it on the session's UI thread.
/// </summary>
public sealed class HeadlessSession : IAsyncInitializer, IAsyncDisposable
{
    private HeadlessUnitTestSession? _session;

    private HeadlessUnitTestSession Session =>
        _session ?? throw new InvalidOperationException("The headless session has not been initialized.");

    /// <inheritdoc />
    public Task InitializeAsync()
    {
        _session = HeadlessUnitTestSession.StartNew(typeof(HeadlessTestAppBuilder));
        return Task.CompletedTask;
    }

    /// <summary>
    /// Runs <paramref name="action" /> on the UI thread.
    /// </summary>
    public Task Dispatch(Action action) => Session.Dispatch(action, CancellationToken.None);

    /// <summary>
    /// Runs <paramref name="func" /> on the UI thread and returns its result.
    /// </summary>
    public Task<TResult> Dispatch<TResult>(Func<TResult> func) => Session.Dispatch(func, CancellationToken.None);

    /// <summary>
    /// Runs the asynchronous <paramref name="func" /> on the UI thread and returns its result.
    /// </summary>
    public Task<TResult> Dispatch<TResult>(Func<Task<TResult>> func) =>
        Session.Dispatch(func, CancellationToken.None);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_session is not null)
        {
            await _session.DisposeAsync();
            _session = null;
        }
    }
}