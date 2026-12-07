using System.IO.Abstractions;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.Core.Storage.Models;
using QMM.Core.Storage.Services;

using TUnit.Core.Enums;

namespace QMM.Tests.Integration.Storage.WhenCopyingFolder;

/// <summary>
/// Symbolic links on the real file system. Linux only: creating links on Windows needs extra rights.
/// </summary>
[ExcludeOn(OS.Windows)]
public sealed class ForLinks : IDisposable
{
    private readonly FileSystem _fileSystem = new();
    private readonly string _root = Path.Combine(Path.GetTempPath(), "qmm-folder-copy-" + Guid.NewGuid().ToString("N"));

    public ForLinks()
    {
        Directory.CreateDirectory(Path.Combine(_root, "source"));
        Directory.CreateDirectory(Path.Combine(_root, "outside"));
        File.WriteAllText(Path.Combine(_root, "outside", "secret.txt"), "secret");
        File.WriteAllText(Path.Combine(_root, "source", "modmanifest.json"), "{}");
        File.CreateSymbolicLink(Path.Combine(_root, "source", "linked.txt"), Path.Combine(_root, "outside", "secret.txt"));
        Directory.CreateSymbolicLink(Path.Combine(_root, "source", "linked-folder"), Path.Combine(_root, "outside"));
    }

    private string Source => Path.Combine(_root, "source");

    private string Destination => Path.Combine(_root, "destination");

    private FolderCopier Copier => new(_fileSystem, new LimitedStreamCopier(_fileSystem), NullLogger<FolderCopier>.Instance);

    [Test]
    public async Task SkipLinks_LeavesThemOut()
    {
        await Copier.CopyAsync(Source, Destination, new FolderCopyOptions(SkipLinks: true));

        await Assert.That(File.Exists(Path.Combine(Destination, "modmanifest.json"))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(Destination, "linked.txt"))).IsFalse();
        await Assert.That(Directory.Exists(Path.Combine(Destination, "linked-folder"))).IsFalse();
    }

    [Test]
    public async Task WithoutSkipLinks_TheirTargetsAreCopied()
    {
        await Copier.CopyAsync(Source, Destination);

        await Assert.That(File.ReadAllText(Path.Combine(Destination, "linked.txt"))).IsEqualTo("secret");
        await Assert.That(File.ReadAllText(Path.Combine(Destination, "linked-folder", "secret.txt"))).IsEqualTo("secret");
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}