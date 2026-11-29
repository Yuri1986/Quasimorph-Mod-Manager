using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Models;
using QMM.Platform.Linux.Trash.Services;
using QMM.Platform.MacOS.Trash.Services;
using QMM.Platform.Shared.Host.Services;
using QMM.Platform.Shared.Processes.Services;
using QMM.Platform.Windows.Trash.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Integration.Trash.WhenTrashingOnDisk;

// Spec acceptance test 10 (trash part): a real folder goes to the real trash of the OS the tests run on.
public class ForSystemTrash : OnDiskTrashTestBase
{
    [Test]
    public async Task MovesARealFolder_ToTheOsTrash()
    {
        var systemTrashes = await SystemTrashesForThisOs();
        var folder = CreateModFolder($"qmm-trash-test-{Guid.NewGuid():N}");

        var result = await Trash(systemTrashes).MoveToTrashAsync(folder, CancellationToken.None);

        await Assert.That(result.Destination).IsEqualTo(TrashDestination.SystemTrash);
        await Assert.That(Directory.Exists(folder)).IsFalse();
        await Assert.That(Directory.Exists(Paths.TrashFolder)).IsFalse();
    }

    private static async Task<ISystemTrash[]> SystemTrashesForThisOs()
    {
        var runner = new SystemProcessRunner();
        if (OperatingSystem.IsWindows())
        {
            return [new WindowsRecycleBin(new System.IO.Abstractions.FileSystem())];
        }

        if (OperatingSystem.IsMacOS())
        {
            return [new FinderTrash(runner), new MacOSHomeTrash(new System.IO.Abstractions.FileSystem(), new SystemEnvironment())];
        }

        Skip.Unless(await HasGioAsync(runner), "gio isn't installed (for example in the Docker test image).");
        return [new GioTrash(runner)];
    }

    private static async Task<bool> HasGioAsync(SystemProcessRunner runner)
    {
        try
        {
            return await runner.RunAsync(new ProcessRequest("gio", ["help"]), null, CancellationToken.None) == 0;
        }
        catch (ProcessStartException)
        {
            return false;
        }
    }
}