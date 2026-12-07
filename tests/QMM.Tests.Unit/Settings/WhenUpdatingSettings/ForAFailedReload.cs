using Microsoft.Extensions.Configuration;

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

    public ForAFailedReload()
    {
        _paths.SettingsFile.Returns("settings.json");
        _file.LoadAsync(default!).ReturnsForAnyArgs(new SettingsFile { LogRetentionDays = 7 });
        _configuration.When(configuration => configuration.Reload()).Throw(new InvalidOperationException("Reload failed."));
        _reader = new SettingsFileReader(_file, _paths);
        _store = new SettingsStore(_file, _paths, _configuration, _reader);
    }

    public void Dispose() => _store.Dispose();

    [Test]
    public async Task TheNextReadTakesTheFileNotTheContentHandedOverForTheReload()
    {
        await Assert.That(() => _store.UpdateAsync(file => file with { LogRetentionDays = 30 }))
            .Throws<InvalidOperationException>();

        var read = _reader.Read();

        await Assert.That(read.Content.LogRetentionDays).IsEqualTo(7);
    }
}