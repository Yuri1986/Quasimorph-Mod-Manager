using Microsoft.Extensions.Logging.Testing;

using QMM.Core.LoadOrder.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Unit.Installation;

namespace QMM.Tests.Unit.LoadOrder;

/// <summary>
/// The load-order service over the real <c>modprefs.json</c> store on an in-memory file system.
/// </summary>
public abstract class LoadOrderTestBase : InstallTestBase
{
    protected LoadOrderTestBase()
    {
        Service = new LoadOrderService(Pipeline.ModPrefs, new LoadOrderEditor(), new LoadOrderSorter(), Logger);
    }

    protected FakeLogger<LoadOrderService> Logger { get; } = new();

    protected LoadOrderService Service { get; }

    protected LibraryFixture Fixture { get; } = new();

    protected string[] Backups() =>
        FileSystem.Directory.GetFiles(Pipeline.GameDataFolder, "modprefs.json.qmm-*.bak");
}