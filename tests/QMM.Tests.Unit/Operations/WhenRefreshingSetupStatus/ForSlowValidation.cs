using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Operations.Services;
using QMM.App.Operations.ViewModels;
using QMM.App.Shell.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Operations.WhenRefreshingSetupStatus;

// The validators touch the file system (a folder on a sleeping network drive can take seconds), so they mustn't run on
// the UI thread.
public sealed class ForSlowValidation : OperationsTestBase, IDisposable
{
    private readonly SetupBannerViewModel _banner = new(new RecordingSettingsWindowOpener());
    private readonly OperationMarkersViewModel _markers = new();
    private readonly BlockingGate _gate = new();
    private Action<QmmSettings, string?>? _onChange;

    public void Dispose() => _gate.Dispose();

    [Test]
    public async Task TheValidatorsRunOffTheCallersThread()
    {
        Invalidate(SettingKey.ModsFolder, "Mods folder: not set");
        Validation.When(validation => validation.Validate(Arg.Any<SettingKey[]>())).Do(_ => _gate.Wait());
        using var monitor = CreateMonitor();

        var returned = await _gate.ReturnsWhileClosedAsync(() =>
        {
            monitor.Start();
            return monitor.Refreshed;
        });

        await Assert.That(returned).IsTrue();
        await Assert.That(_banner.IsVisible).IsTrue();
    }

    [Test]
    public async Task AnOlderRefreshThatFinishesLast_DoesNotOverwriteTheNewerResult()
    {
        // The first check sees a missing mods folder but finishes only after a second check found everything valid.
        // The first check is held until the test lets it go (BlockingGate opens as soon as its call returns a task,
        // which could let the first check finish before the second one started).
        var calls = 0;
        var firstChecking = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var releaseFirst = new ManualResetEventSlim();
        Validation.Validate(Arg.Any<SettingKey[]>()).Returns(call =>
        {
            var keys = call.ArgAt<SettingKey[]>(0).Distinct().ToArray();
            if (Interlocked.Increment(ref calls) == 1)
            {
                firstChecking.TrySetResult();
                releaseFirst.Wait(TimeSpan.FromSeconds(30));
                return [.. keys.Select(key => new SettingValidationResult(key, key != SettingKey.ModsFolder, "Mods folder: not set", null))];
            }

            return [.. keys.Select(key => new SettingValidationResult(key, true, null, null))];
        });
        using var monitor = CreateMonitor();

        monitor.Start();
        var first = monitor.Refreshed;
        await firstChecking.Task.WaitAsync(TimeSpan.FromSeconds(10));
        _onChange!(Current, null);
        await monitor.Refreshed;
        releaseFirst.Set();
        await first;

        await Assert.That(_banner.IsVisible).IsFalse();
    }

    [Test]
    public async Task ARefreshStillRunningAtDispose_ShowsNothing()
    {
        Invalidate(SettingKey.ModsFolder, "Mods folder: not set");
        var validating = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        Validation.When(validation => validation.Validate(Arg.Any<SettingKey[]>())).Do(_ =>
        {
            validating.TrySetResult();
            release.Wait(TimeSpan.FromSeconds(30));
        });
        var monitor = CreateMonitor();

        monitor.Start();
        await validating.Task.WaitAsync(TimeSpan.FromSeconds(10));
        monitor.Dispose();
        release.Set();
        await monitor.Refreshed;

        await Assert.That(_banner.IsVisible).IsFalse();
    }

    private SetupStatusMonitor CreateMonitor()
    {
        Settings.OnChange(Arg.Do<Action<QmmSettings, string?>>(listener => _onChange = listener))
            .Returns(Substitute.For<IDisposable>());
        return new SetupStatusMonitor(Settings, Preflight, Catalogue, Validation, _banner, _markers,
            new RecordingSettingsWindowOpener(), new ImmediateUiDispatcher(), NullLogger<SetupStatusMonitor>.Instance);
    }
}