using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.Installation.Services;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Abstractions;
using QMM.Core.ModPrefs.Models;
using QMM.Core.Trash.Abstractions;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Unit.Installation;

/// <summary>
/// The bookkeeping after an install over substitutes for the state store, the trash and modprefs.json; the load order
/// can be updated unless a test says otherwise.
/// </summary>
public abstract class InstallBookkeeperTestBase
{
    protected static readonly ModStateEntry Entry =
        new("Folder", "Nice Mod", "NiceMod", new ManualModSource(), null, FakeClock.DefaultStart);

    protected InstallBookkeeperTestBase()
    {
        ModsFolder = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "mods");
        ModPrefs.UpdateAsync(Arg.Any<Func<ModLoadOrder, ModLoadOrder>>(), Arg.Any<CancellationToken>()).Returns(ModPrefsUpdate.Changed(new ModLoadOrder([], [])));
        Bookkeeper = new InstallBookkeeper(FileSystem, StateStore, Trash, ModPrefs, Log);
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected IModStateStore StateStore { get; } = Substitute.For<IModStateStore>();

    protected ITrash Trash { get; } = Substitute.For<ITrash>();

    protected IModPrefsStore ModPrefs { get; } = Substitute.For<IModPrefsStore>();

    protected FakeLogger<InstallBookkeeper> Log { get; } = new();

    protected InstallBookkeeper Bookkeeper { get; }

    protected string ModsFolder { get; }
}