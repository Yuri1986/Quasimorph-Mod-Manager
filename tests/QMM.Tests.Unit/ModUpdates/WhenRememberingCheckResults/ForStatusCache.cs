using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenRememberingCheckResults;

public class ForStatusCache
{
    private const string Folder = "1000001 Mod";

    private readonly ModUpdateStatusCache _cache = new(new FixedAppDataLocation(Path.GetTempPath()));
    private int _changes;

    public ForStatusCache()
    {
        _cache.Changed += (_, _) => _changes++;
    }

    private static ModUpdateCheckResult Result(Dictionary<string, RemoteModVersion> versions, params string[] answered) =>
        new([], versions, [], new HashSet<string>(answered, StringComparer.OrdinalIgnoreCase));

    private static Dictionary<string, RemoteModVersion> Banned() => new() { [Folder] = new(RemoteModVersionKind.Banned) };

    [Test]
    public async Task AFolderAnsweredWithoutAVersion_ForgetsAnEarlierBan()
    {
        _cache.Apply(Result(Banned(), Folder));

        _cache.Apply(Result([], Folder));

        await Assert.That(_cache.Get(Folder)).IsNull();
    }

    [Test]
    public async Task AFolderWhoseSourceCouldNotBeAsked_KeepsWhatAnEarlierCheckFound()
    {
        _cache.Apply(Result(Banned(), Folder));

        _cache.Apply(Result([]));

        await Assert.That(_cache.Get(Folder)!.Kind).IsEqualTo(RemoteModVersionKind.Banned);
    }

    [Test]
    public async Task Remove_ForgetsTheFolder_AndSaysSo()
    {
        _cache.Apply(Result(Banned(), Folder));
        var before = _changes;

        _cache.Remove(Folder.ToUpperInvariant());
        _cache.Remove(Folder);

        await Assert.That(_cache.Get(Folder)).IsNull();
        await Assert.That(_changes - before).IsEqualTo(1);
    }

    [Test]
    public async Task OnACaseSensitiveFileSystem_FoldersDifferingInCase_KeepTheirOwnVersions()
    {
        var cache = new ModUpdateStatusCache(new FixedAppDataLocation(Path.GetTempPath()) { PathComparison = StringComparison.Ordinal });
        cache.Apply(new ModUpdateCheckResult(
            [],
            new Dictionary<string, RemoteModVersion>(StringComparer.Ordinal)
            {
                ["Mod"] = new(RemoteModVersionKind.Banned),
                ["mod"] = RemoteModVersion.ReleaseMissing,
            },
            [],
            new HashSet<string>(["Mod", "mod"], StringComparer.Ordinal)));

        cache.Remove("mod");

        await Assert.That(cache.Get("Mod")!.Kind).IsEqualTo(RemoteModVersionKind.Banned);
        await Assert.That(cache.Get("mod")).IsNull();
    }

    [Test]
    public async Task OnACaseInsensitiveFileSystem_AFolderIsFoundInAnyCase()
    {
        var cache = new ModUpdateStatusCache(
            new FixedAppDataLocation(Path.GetTempPath()) { PathComparison = StringComparison.OrdinalIgnoreCase });
        cache.Apply(Result(Banned(), Folder));

        await Assert.That(cache.Get(Folder.ToUpperInvariant())!.Kind).IsEqualTo(RemoteModVersionKind.Banned);
    }
}