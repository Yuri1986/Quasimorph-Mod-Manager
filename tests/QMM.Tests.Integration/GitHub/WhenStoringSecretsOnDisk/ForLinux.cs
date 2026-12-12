using System.IO.Abstractions;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.Storage.Services;
using QMM.Platform.Linux.Secrets.Services;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Integration.GitHub.WhenStoringSecretsOnDisk;

[UnsupportedOSPlatform("windows")]
public sealed class ForLinux : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "qmm-secrets-" + Guid.NewGuid().ToString("N"));
    private readonly LinuxSecretStore _store;

    public ForLinux()
    {
        var paths = new AppDataPaths(new FileSystem(), new AppDataOptions(Path.Combine(_root, "app-data")), new FixedAppDataLocation(_root), new PathContainment(new FileSystem(), new FixedAppDataLocation(_root)));
        _store = new LinuxSecretStore(new FileSystem(), paths, NullLogger<LinuxSecretStore>.Instance);
    }

    private string SecretFile => Path.Combine(_root, "app-data", "secrets", "github-token");

    [Before(Test)]
    public void SkipOnWindows() => Skip.When(OperatingSystem.IsWindows(), "Unix file modes exist only on Linux.");

    [Test]
    public async Task TheSecret_IsAFileOnlyTheUserCanRead_InAFolderOnlyTheUserCanOpen()
    {
        _store.Set("github-token", "ghp_secret");

        await Assert.That(File.GetUnixFileMode(SecretFile)).IsEqualTo(LinuxSecretStore.FileMode);
        await Assert.That(File.GetUnixFileMode(Path.GetDirectoryName(SecretFile)!)).IsEqualTo(LinuxSecretStore.FolderMode);
        await Assert.That(_store.Get("github-token")).IsEqualTo("ghp_secret");
        await Assert.That(Directory.EnumerateFiles(Path.GetDirectoryName(SecretFile)!, "*" + AtomicFileWriter.TemporarySuffix + "*")).IsEmpty();
    }

    [Test]
    public async Task ReplacingIt_KeepsThePermissions_AndDeletingRemovesTheFile()
    {
        _store.Set("github-token", "one");
        _store.Set("github-token", "two");

        await Assert.That(_store.Get("github-token")).IsEqualTo("two");
        await Assert.That(File.GetUnixFileMode(SecretFile)).IsEqualTo(LinuxSecretStore.FileMode);

        _store.Delete("github-token");

        await Assert.That(File.Exists(SecretFile)).IsFalse();
        await Assert.That(_store.Get("github-token")).IsNull();
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}