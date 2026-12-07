using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;
using QMM.Core.Storage.Abstractions;

namespace QMM.Tests.Unit.Settings.WhenUpdatingSettings;

public sealed class ForAFailedReload : IDisposable
{
    private readonly IJsonFileStore<SettingsFile> _file = Substitute.For<IJsonFileStore<SettingsFile>>();
    private readonly IAppDataPaths _paths = Substitute.For<IAppDataPaths>();
    private readonly IConfigurationRoot _configuration = Substitute.For<IConfigurationRoot>();
    private readonly SettingsFileReader _reader;
    private readonly SettingsStore _store;
    private readonly FakeLogger<SettingsStore> _logger = new();

    public ForAFailedReload()
    {
        _paths.SettingsFile.Returns("settings.json");
        _file.LoadAsync(default!).ReturnsForAnyArgs(new SettingsFile { LogRetentionDays = 7 });
        _configuration.When(configuration => configuration.Reload()).Throw(new InvalidOperationException("Reload failed."));
        var handoff = new SavedSettingsHandoff();
        _reader = new SettingsFileReader(_file, _paths, handoff);
        _store = new SettingsStore(_file, _paths, _configuration, handoff, _logger);
    }

    public void Dispose() => _store.Dispose();

    [Test]
    public async Task TheSaveStillSucceeds_AndTheFailureIsLoggedAsAnError()
    {
        await _store.UpdateAsync(file => file with { LogRetentionDays = 30 });

        await _file.ReceivedWithAnyArgs(1).SaveAsync(default!, default!, default);
        var errors = _logger.Collector.GetSnapshot().Where(record => record.Level == LogLevel.Error).ToList();
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(errors[0].Exception).IsTypeOf<InvalidOperationException>();
    }

    [Test]
    public async Task TheNextReadTakesTheFileNotTheContentHandedOverForTheReload()
    {
        await _store.UpdateAsync(file => file with { LogRetentionDays = 30 });

        var read = _reader.Read();

        await Assert.That(read.Content.LogRetentionDays).IsEqualTo(7);
    }
}