using Avalonia.Threading;

using QMM.App.Threading.Services;
using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Threading.WhenInvokingOnTheUiThread;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldRunTheWorkOnTheUiThread
{
    private readonly HeadlessSession _session;

    public ShouldRunTheWorkOnTheUiThread(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task WhenCalledFromAPoolThread()
    {
        var onUiThread = await _session.Dispatch(async () =>
        {
            var dispatcher = new AvaloniaUiDispatcher();
            return await Task.Run(() => dispatcher.InvokeAsync(() => Task.FromResult(Dispatcher.UIThread.CheckAccess())));
        });

        await Assert.That(onUiThread).IsTrue();
    }

    [Test]
    public async Task AtOnce_WhenAlreadyOnTheUiThread()
    {
        var ranAtOnce = await _session.Dispatch(() =>
        {
            var ran = false;
            var task = new AvaloniaUiDispatcher().InvokeAsync(() =>
            {
                ran = true;
                return Task.CompletedTask;
            });
            return ran && task.IsCompleted;
        });

        await Assert.That(ranAtOnce).IsTrue();
    }

    [Test]
    public async Task AndPassItsExceptionBack()
    {
        var failed = await _session.Dispatch(async () =>
        {
            var dispatcher = new AvaloniaUiDispatcher();
            try
            {
                await Task.Run(() => dispatcher.InvokeAsync<int>(() => throw new InvalidOperationException("boom")));
                return false;
            }
            catch (InvalidOperationException)
            {
                return true;
            }
        });

        await Assert.That(failed).IsTrue();
    }

    [Test]
    public async Task AndFaultItsTask_WhenTheWorkThrowsAtOnceOnTheUiThread()
    {
        var (escaped, genericFaulted, faulted) = await _session.Dispatch(() =>
        {
            var dispatcher = new AvaloniaUiDispatcher();
            try
            {
                var generic = dispatcher.InvokeAsync<int>(() => throw new InvalidOperationException("sync"));
                var plain = dispatcher.InvokeAsync(() => throw new InvalidOperationException("sync"));
                return (false, generic.Exception?.InnerException is InvalidOperationException,
                    plain.Exception?.InnerException is InvalidOperationException);
            }
            catch (InvalidOperationException)
            {
                return (true, false, false);
            }
        });

        await Assert.That(escaped).IsFalse();
        await Assert.That(genericFaulted).IsTrue();
        await Assert.That(faulted).IsTrue();
    }
}