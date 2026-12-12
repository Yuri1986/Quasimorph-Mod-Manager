using System.IO.Abstractions;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.AppData.Models;
using QMM.Core.AppData.Services;
using QMM.Core.Storage.Services;
using QMM.Platform.Windows.Secrets.Services;
using QMM.Tests.Common.AppData.Services;

namespace QMM.Tests.Integration.GitHub.WhenStoringSecretsOnDisk;

[SupportedOSPlatform("windows")]
public sealed class ForWindows : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "qmm-secrets-" + Guid.NewGuid().ToString("N"));
    private readonly WindowsSecretStore _store;

    public ForWindows()
    {
        var paths = new AppDataPaths(new FileSystem(), new AppDataOptions(Path.Combine(_root, "app-data")), new FixedAppDataLocation(_root), new PathContainment(new FileSystem(), new FixedAppDataLocation(_root)));
        _store = new WindowsSecretStore(new FileSystem(), paths, NullLogger<WindowsSecretStore>.Instance);
    }

    [Before(Test)]
    public void SkipOffWindows() => Skip.When(!OperatingSystem.IsWindows(), "DPAPI exists only on Windows.");

    [Test]
    public async Task TheSecret_IsEncrypted_AndReadsBack()
    {
        _store.Set("github-token", "ghp_secret");

        var file = Path.Combine(_root, "app-data", "secrets", "github-token.dpapi");
        var bytes = await File.ReadAllBytesAsync(file);
        await Assert.That(System.Text.Encoding.UTF8.GetString(bytes)).DoesNotContain("ghp_secret");
        await Assert.That(_store.Get("github-token")).IsEqualTo("ghp_secret");

        _store.Delete("github-token");

        await Assert.That(File.Exists(file)).IsFalse();
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}