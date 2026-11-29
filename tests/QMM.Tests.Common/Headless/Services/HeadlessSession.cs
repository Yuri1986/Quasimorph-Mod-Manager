using Avalonia.Headless;

using TUnit.Core.Interfaces;

namespace QMM.Tests.Common.Headless.Services;

/// <summary>
/// TUnit fixture around <see cref="HeadlessUnitTestSession" />. Share it once per assembly with
/// <c>[ClassDataSource&lt;HeadlessSession&gt;(Shared = SharedType.PerAssembly)]</c> and run every UI
/// interaction through <see cref="Dispatch(Action)" />, which executes it on the session's UI thread.
/// </summary>
/// <remarks>
/// The session recreates the Avalonia application for every dispatch (per-test isolation), so a test does all its UI
/// work in one dispatch, and dispatches run one at a time: an asynchronous dispatch of one test must not have the
/// application recreated under it by a parallel test.
/// </remarks>
public sealed class HeadlessSession : IAsyncInitializer, IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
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
    public Task Dispatch(Action action) => Serialized(() => Session.Dispatch(action, CancellationToken.None));

    /// <summary>
    /// Runs <paramref name="func" /> on the UI thread and returns its result.
    /// </summary>
    public Task<TResult> Dispatch<TResult>(Func<TResult> func) =>
        Serialized(() => Session.Dispatch(func, CancellationToken.None));

    /// <summary>
    /// Runs the asynchronous <paramref name="func" /> on the UI thread and returns its result.
    /// </summary>
    public Task<TResult> Dispatch<TResult>(Func<Task<TResult>> func) =>
        Serialized(() => Session.Dispatch(func, CancellationToken.None));

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_session is not null)
        {
            await _session.DisposeAsync();
            _session = null;
        }

        _gate.Dispose();
    }

    private async Task Serialized(Func<Task> dispatch)
    {
        await _gate.WaitAsync();
        try
        {
            await dispatch();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<TResult> Serialized<TResult>(Func<Task<TResult>> dispatch)
    {
        await _gate.WaitAsync();
        try
        {
            return await dispatch();
        }
        finally
        {
            _gate.Release();
        }
    }
}