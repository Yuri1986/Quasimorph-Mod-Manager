using System.Runtime.CompilerServices;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using NSubstitute;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Abstractions;

namespace QMM.Tests.Unit.Settings.WhenUpdatingSettings;

/// <summary>
/// The configuration reload after a save takes the content just written: the file is read once per save (by the
/// store, before the change), not again by the reload.
/// </summary>
public class ShouldReloadFromTheSavedContent : SettingsTestBase
{
    private readonly IJsonFileStore<SettingsFile> _file = Substitute.For<IJsonFileStore<SettingsFile>>();
    private readonly StrongBox<SettingsFile?> _content = new();

    public ShouldReloadFromTheSavedContent()
    {
        _file.LoadAsync(default!).ReturnsForAnyArgs(_ => Task.FromResult(_content.Value));
        _file.SaveAsync(default!, default!).ReturnsForAnyArgs(call =>
        {
            _content.Value = call.ArgAt<SettingsFile>(1);
            return Task.CompletedTask;
        });
        ConfigureServices = services => services.AddSingleton(_file);
    }

    [Test]
    public async Task WithoutReadingTheFileAgain()
    {
        using var services = BuildServices();
        var monitor = services.GetRequiredService<IOptionsMonitor<QmmSettings>>();
        _ = monitor.CurrentValue;
        _file.ClearReceivedCalls();

        await services.GetRequiredService<ISettingsStore>().UpdateAsync(file => file with { LogRetentionDays = 30 });

        await _file.ReceivedWithAnyArgs(1).LoadAsync(default!);
        await Assert.That(monitor.CurrentValue.LogRetentionDays).IsEqualTo(30);
    }

    [Test]
    public async Task AndNotifyOncePerSave_WithTheSavedValues()
    {
        _content.Value = new SettingsFile { LogLevel = LogLevelSetting.Debug };
        using var services = BuildServices();
        var monitor = services.GetRequiredService<IOptionsMonitor<QmmSettings>>();
        var notified = new List<QmmSettings>();
        using var subscription = monitor.OnChange(notified.Add);

        await services.GetRequiredService<ISettingsStore>().UpdateAsync(file => file with { LogRetentionDays = 30 });

        await Assert.That(notified).HasSingleItem();
        await Assert.That(notified[0].LogRetentionDays).IsEqualTo(30);
        await Assert.That(notified[0].LogLevel).IsEqualTo(LogLevelSetting.Debug);
        var lastResult = services.GetRequiredService<ISettingsFileReader>().LastResult!;
        await Assert.That(lastResult.Status).IsEqualTo(SettingsFileStatus.Loaded);
        await Assert.That(lastResult.Content.LogRetentionDays).IsEqualTo(30);
    }
}