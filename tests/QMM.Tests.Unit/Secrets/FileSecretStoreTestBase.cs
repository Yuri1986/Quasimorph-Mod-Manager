using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.Storage.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Secrets;

/// <summary>
/// A <see cref="TestFileSecretStore" /> on a fake file system, with its secrets in <c>&lt;AppData&gt;/secrets</c>.
/// </summary>
public abstract class FileSecretStoreTestBase
{
    protected const string SecretName = "github-token";

    protected FileSecretStoreTestBase()
    {
        var paths = Substitute.For<IAppDataPaths>();
        var secrets = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-appdata", "secrets");
        paths.SecretsFolder.Returns(secrets);
        SecretFile = FileSystem.Path.Combine(secrets, SecretName);
        Store = new TestFileSecretStore(FileSystem, paths, Logger);
    }

    protected FakeFileSystem FileSystem { get; } = new();

    protected FakeLogger<TestFileSecretStore> Logger { get; } = new();

    protected TestFileSecretStore Store { get; }

    protected string SecretFile { get; }

    /// <summary>
    /// The secret's temporary files (<c>&lt;file&gt;.qmm-tmp-&lt;random&gt;</c>) that exist now.
    /// </summary>
    protected IReadOnlyList<string> TemporaryFiles()
    {
        var folder = FileSystem.Path.GetDirectoryName(SecretFile)!;
        return FileSystem.Directory.Exists(folder)
            ? [.. FileSystem.Directory.EnumerateFiles(folder, SecretName + AtomicFileWriter.TemporarySuffix + "*")]
            : [];
    }
}