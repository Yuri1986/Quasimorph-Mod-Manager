using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Installation.Services;
using QMM.Core.Installation.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Installation.WhenCleaningUpAtStartup;

public sealed class ForModsFolder : IDisposable
{
    private static readonly string ModsFolder = Path.Combine(Path.GetTempPath(), "qmm-unit", "game", "mods");

    private readonly FakeFileSystem _fileSystem = new();
    private readonly IModsFolderResolver _resolver = Substitute.For<IModsFolderResolver>();
    private readonly IInstallLeftoverCleaner _cleaner = Substitute.For<IInstallLeftoverCleaner>();
    private readonly BlockingGate _gate = new();

    public ForModsFolder()
    {
        _resolver.Resolve(Arg.Any<QmmSettings>()).Returns(ModsFolder);
    }

    public void Dispose() => _gate.Dispose();

    [Test]
    public async Task AnExistingModsFolderIsCleaned()
    {
        _fileSystem.Directory.CreateDirectory(ModsFolder);
        using var exiting = new CancellationTokenSource();

        await Create().RunAsync(exiting.Token);

        await _cleaner.Received(1).CleanAsync(ModsFolder, exiting.Token);
    }

    [Test]
    public async Task AMissingModsFolderIsLeftAlone()
    {
        await Create().RunAsync();

        await _cleaner.DidNotReceiveWithAnyArgs().CleanAsync(default!, default);
    }

    [Test]
    public async Task TheChecksRunOffTheCallersThread()
    {
        // Even the check that the mods folder exists can block (a sleeping network drive).
        _fileSystem.Directory.CreateDirectory(ModsFolder);
        _resolver.Resolve(Arg.Any<QmmSettings>()).Returns(_ =>
        {
            _gate.Wait();
            return ModsFolder;
        });

        var returned = await _gate.ReturnsWhileClosedAsync(() => Create().RunAsync());

        await Assert.That(returned).IsTrue();
        await _cleaner.ReceivedWithAnyArgs(1).CleanAsync(default!, default);
    }

    private StartupInstallCleanup Create() =>
        new(new FakeSettingsMonitor(), _resolver, _fileSystem, _cleaner, NullLogger<StartupInstallCleanup>.Instance);
}