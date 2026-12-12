using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Installation.Abstractions;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Models;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.Workshop;

/// <summary>
/// A <see cref="WorkshopItemsInstaller" /> whose SteamCMD downloads every item, with a substitute source per item
/// (<see cref="Sources" />, by Workshop ID) and a substitute installer.
/// </summary>
public abstract class WorkshopItemsInstallerTestBase
{
    protected WorkshopItemsInstallerTestBase()
    {
        var factory = Substitute.For<IWorkshopModSourceFactory>();
        SteamCmd.DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(call => new SteamCmdDownloadResult(
                [.. call.Arg<IEnumerable<ulong>>().Select(id => new SteamCmdItemResult(id, $"content-{id}", null))],
                null));
        factory.Create(Arg.Any<ulong>(), Arg.Any<string>(), Arg.Any<WorkshopItemDetails?>()).Returns(call =>
        {
            var source = Substitute.For<IModSource>();
            source.SourceFolder.Returns(call.ArgAt<string>(1));
            Sources[call.ArgAt<ulong>(0)] = source;
            return source;
        });
        Items = new WorkshopItemsInstaller(SteamCmd, factory, Installer, NullLogger<WorkshopItemsInstaller>.Instance);
    }

    protected ISteamCmdClient SteamCmd { get; } = Substitute.For<ISteamCmdClient>();

    protected IModInstaller Installer { get; } = Substitute.For<IModInstaller>();

    protected Dictionary<ulong, IModSource> Sources { get; } = [];

    protected WorkshopItemsInstaller Items { get; }

    protected static WorkshopInstallRequest Request(ulong id) => new(id, $"Mod {id}", null);

    protected async Task InstallAllAsync(params WorkshopInstallRequest[] requests)
    {
        await foreach (var _ in Items.InstallAsync(requests))
        {
        }
    }
}