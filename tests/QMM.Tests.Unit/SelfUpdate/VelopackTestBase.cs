using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.SelfUpdate.Abstractions;
using QMM.App.SelfUpdate.Services;
using QMM.Tests.Common.Versioning.Services;

using Velopack;

namespace QMM.Tests.Unit.SelfUpdate;

/// <summary>
/// The Velopack service for a running 0.1.0, over a substitute update manager.
/// </summary>
public abstract class VelopackTestBase
{
    protected const string Running = "0.1.0";

    protected VelopackTestBase()
    {
        Manager.IsInstalled.Returns(true);
        Service = new VelopackSelfUpdateService(Manager, new FixedVersionProvider(Running), NullLogger<VelopackSelfUpdateService>.Instance);
    }

    protected IVelopackUpdateManager Manager { get; } = Substitute.For<IVelopackUpdateManager>();

    protected VelopackSelfUpdateService Service { get; }

    protected static UpdateInfo Update(string version, bool downgrade = false, string? notes = "Fixes.") =>
        new(
            new VelopackAsset
            {
                PackageId = "QuasimorphModManager",
                Version = SemanticVersion.Parse(version),
                Type = VelopackAssetType.Full,
                FileName = $"QuasimorphModManager-{version}-win-x64-full.nupkg",
                NotesMarkdown = notes!,
            },
            downgrade,
            null!,
            []);

    protected void Offers(UpdateInfo? update) =>
        Manager.CheckForUpdatesAsync(Arg.Any<bool>()).Returns(Task.FromResult(update));
}