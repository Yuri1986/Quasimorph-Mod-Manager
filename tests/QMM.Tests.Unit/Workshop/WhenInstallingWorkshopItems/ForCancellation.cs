using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Installation.Abstractions;
using QMM.Core.Installation.Models;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Models;
using QMM.Core.Workshop.Services;
using QMM.Core.WorkshopApi.Models;

namespace QMM.Tests.Unit.Workshop.WhenInstallingWorkshopItems;

public class ForCancellation
{
    private readonly ISteamCmdClient _steamCmd = Substitute.For<ISteamCmdClient>();
    private readonly IWorkshopModSourceFactory _factory = Substitute.For<IWorkshopModSourceFactory>();
    private readonly IModInstaller _installer = Substitute.For<IModInstaller>();
    private readonly Dictionary<ulong, IModSource> _sources = [];
    private readonly WorkshopItemsInstaller _items;

    public ForCancellation()
    {
        _steamCmd.DownloadAsync(Arg.Any<IEnumerable<ulong>>(), Arg.Any<IProgress<string>?>(), Arg.Any<CancellationToken>())
            .Returns(call => new SteamCmdDownloadResult(
                [.. call.Arg<IEnumerable<ulong>>().Select(id => new SteamCmdItemResult(id, $"content-{id}", null))],
                null));
        _factory.Create(Arg.Any<ulong>(), Arg.Any<string>(), Arg.Any<WorkshopItemDetails?>()).Returns(call =>
        {
            var source = Substitute.For<IModSource>();
            source.SourceFolder.Returns(call.ArgAt<string>(1));
            _sources[call.ArgAt<ulong>(0)] = source;
            return source;
        });
        _items = new WorkshopItemsInstaller(_steamCmd, _factory, _installer, NullLogger<WorkshopItemsInstaller>.Instance);
    }

    private static WorkshopInstallRequest Request(ulong id) => new(id, $"Mod {id}", null);

    [Test]
    public async Task ACancelledInstall_DeletesTheCopiesOfTheCurrentAndEveryLaterItem()
    {
        _installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>())
            .Returns<Task<ModInstallResult>>(_ => throw new OperationCanceledException());

        async Task InstallAllAsync()
        {
            await foreach (var _ in _items.InstallAsync([Request(1), Request(2), Request(3)]))
            {
            }
        }

        await Assert.That(InstallAllAsync).Throws<OperationCanceledException>();
        await Assert.That(_sources.Keys).IsEquivalentTo([1UL, 2UL, 3UL]);
        foreach (var source in _sources.Values)
        {
            await source.Received(1).CleanUpAsync(Arg.Any<CancellationToken>());
        }
    }

    [Test]
    public async Task ACallerThatStopsEarly_LeavesNoCopiesOfTheItemsItNeverReached()
    {
        _installer.InstallAsync(Arg.Any<IModSource>(), Arg.Any<CancellationToken>())
            .Returns(new ModInstallResult(ModInstallStatus.Installed, "1 Mod", "Mod", TargetFolderReason.New, [], [], true, [], []));

        await foreach (var _ in _items.InstallAsync([Request(1), Request(2), Request(3)]))
        {
            break;
        }

        await _sources[1].DidNotReceive().CleanUpAsync(Arg.Any<CancellationToken>());
        await _sources[2].Received(1).CleanUpAsync(Arg.Any<CancellationToken>());
        await _sources[3].Received(1).CleanUpAsync(Arg.Any<CancellationToken>());
    }
}