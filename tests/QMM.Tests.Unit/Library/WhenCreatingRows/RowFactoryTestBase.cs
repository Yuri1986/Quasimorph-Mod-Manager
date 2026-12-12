using NSubstitute;

using QMM.App.Library.Services;
using QMM.App.ModUpdates.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.ModBackups.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Library.WhenCreatingRows;

/// <summary>
/// A row factory whose run started at <see cref="FakeClock.DefaultStart" />, over a substitute for the update commands
/// and a recording backup workflow.
/// </summary>
public abstract class RowFactoryTestBase
{
    protected FakeClock Clock { get; } = new();

    protected IModRowUpdates Updates { get; } = Substitute.For<IModRowUpdates>();

    protected RecordingModBackupWorkflow Backup { get; } = new();

    protected LibraryFixture Fixture { get; } = new();

    protected ModRowFactory CreateFactory() => new(new ModLabelFormatter(new ModSourceDetector()), Updates, Backup, Clock);

    // A mod QMM installed at installedAt.
    protected InstalledMod InstalledAt(string folder, DateTimeOffset installedAt) =>
        Fixture.Mod(folder, folder, state: new ModStateEntry(folder, folder, folder, new ManualModSource(), null, installedAt));
}