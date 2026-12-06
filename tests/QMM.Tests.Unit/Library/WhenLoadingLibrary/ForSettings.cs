using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;

namespace QMM.Tests.Unit.Library.WhenLoadingLibrary;

public class ForSettings : LibraryTestBase
{
    private readonly QmmSettings _settings = new();
    private readonly IModPrefsStore _modPrefs = Substitute.For<IModPrefsStore>();
    private readonly FakeLogger<LibraryLoader> _logger = new();

    private LibraryLoader CreateLoader()
    {
        var options = Substitute.For<IOptionsMonitor<QmmSettings>>();
        options.CurrentValue.Returns(_settings);
        return new LibraryLoader(
            options,
            new ModsFolderResolver(FileSystem),
            CreateScanner(),
            _modPrefs,
            new ModProblemDetector(),
            _logger);
    }

    [Test]
    public async Task WithoutGameOrModsFolder_TheLibraryIsEmpty()
    {
        CreateMod("MCM", "Crynano_ModConfigMenu");

        var snapshot = await CreateLoader().LoadAsync();

        await Assert.That(snapshot).IsSameReferenceAs(LibrarySnapshot.Empty);
        await _modPrefs.DidNotReceiveWithAnyArgs().LoadAsync(default);
    }

    [Test]
    public async Task WithModsFolder_ModsLoadOrderAndProblemsAreRead()
    {
        _settings.ModsFolder = ModsFolder;
        CreateMod("MCM", "Crynano_ModConfigMenu");
        CreateMod("blvcknwh1te_QM_MCM_IngameMenu", "blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu");
        var loadOrder = new ModLoadOrder(["blvcknwh1te_QM_MCM_IngameMenu", "Crynano_ModConfigMenu"], []);
        _modPrefs.LoadAsync(Arg.Any<CancellationToken>()).Returns(loadOrder);

        var snapshot = await CreateLoader().LoadAsync();

        await Assert.That(snapshot.Mods.Select(mod => mod.Folder)).IsEquivalentTo(["MCM", "blvcknwh1te_QM_MCM_IngameMenu"]);
        await Assert.That(snapshot.LoadOrder).IsSameReferenceAs(loadOrder);
        await Assert.That(snapshot.Problems.Single().Kind).IsEqualTo(ModProblemKind.LoadsBeforeDependency);
    }

    [Test]
    public async Task WithModsFolderUnderTheGameFolder_ItIsFound()
    {
        _settings.GameFolder = FileSystem.Path.GetDirectoryName(ModsFolder);
        CreateMod("MCM", "Crynano_ModConfigMenu");

        var snapshot = await CreateLoader().LoadAsync();

        await Assert.That(snapshot.Mods.Single().Folder).IsEqualTo("MCM");
    }

    [Test]
    public async Task WithUnreadableModPrefs_ModsShowWithoutLoadOrder_AndAWarningIsLogged()
    {
        _settings.ModsFolder = ModsFolder;
        CreateMod("MCM", "Crynano_ModConfigMenu");
        _modPrefs.LoadAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new ModPrefsUnreadableException("modprefs.json", "not JSON"));

        var snapshot = await CreateLoader().LoadAsync();

        await Assert.That(snapshot.Mods.Count).IsEqualTo(1);
        await Assert.That(snapshot.LoadOrder).IsNull();
        await Assert.That(_logger.LatestRecord.Level).IsEqualTo(LogLevel.Warning);
    }

    [Test]
    public async Task WithoutGameDataFolder_ModsShowWithoutLoadOrder()
    {
        _settings.ModsFolder = ModsFolder;
        CreateMod("MCM", "Crynano_ModConfigMenu");
        _modPrefs.LoadAsync(Arg.Any<CancellationToken>()).Returns((ModLoadOrder?)null);

        var snapshot = await CreateLoader().LoadAsync();

        await Assert.That(snapshot.Mods.Count).IsEqualTo(1);
        await Assert.That(snapshot.LoadOrder).IsNull();
    }

    [Test]
    public async Task WithStateFromANewerQmm_ModsShowWithSourcesFromTheirFolderNames()
    {
        _settings.ModsFolder = ModsFolder;
        CreateMod("MCM", "Crynano_ModConfigMenu");
        WriteStateFile("""{ "schemaVersion": 99, "mods": {} }""");

        var snapshot = await CreateLoader().LoadAsync();

        await Assert.That(snapshot.Mods.Single().Source).IsTypeOf<ManualModSource>();
        await Assert.That(FileSystem.File.Exists(StateFile)).IsTrue();
    }
}