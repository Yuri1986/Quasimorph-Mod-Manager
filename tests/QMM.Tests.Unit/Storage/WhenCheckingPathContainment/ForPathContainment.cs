using QMM.Core.Storage.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.Storage.WhenCheckingPathContainment;

public class ForPathContainment
{
    private readonly FakeFileSystem _fileSystem = new();

    private string Folder => _fileSystem.Path.Combine(_fileSystem.Path.GetTempPath(), "qmm", "staging");

    private PathContainment Create(StringComparison osComparison) =>
        new(_fileSystem, new FixedAppDataLocation("unused") { PathComparison = osComparison });

    [Test]
    public async Task APathBelowTheFolder_IsInside()
    {
        var containment = Create(StringComparison.Ordinal);

        await Assert.That(containment.IsInside(Folder, _fileSystem.Path.Combine(Folder, "abc", "file.txt"))).IsTrue();
        await Assert.That(containment.IsAtOrInsideExactly(Folder, _fileSystem.Path.Combine(Folder, "abc"))).IsTrue();
    }

    [Test]
    public async Task TheFolderItself_IsNotInside_ButIsAtOrInside()
    {
        var containment = Create(StringComparison.Ordinal);

        await Assert.That(containment.IsInside(Folder, Folder + _fileSystem.Path.DirectorySeparatorChar)).IsFalse();
        await Assert.That(containment.IsAtOrInsideExactly(Folder, Folder + _fileSystem.Path.DirectorySeparatorChar)).IsTrue();
    }

    [Test]
    public async Task ASiblingWithTheSamePrefix_IsNotInside()
    {
        var containment = Create(StringComparison.Ordinal);
        var sibling = Folder + "-old";

        await Assert.That(containment.IsInside(Folder, _fileSystem.Path.Combine(sibling, "file.txt"))).IsFalse();
        await Assert.That(containment.IsAtOrInsideExactly(Folder, sibling)).IsFalse();
    }

    [Test]
    public async Task APathThatClimbsOut_IsNotInside()
    {
        var containment = Create(StringComparison.Ordinal);
        var climbing = _fileSystem.Path.Combine(Folder, "..", "other");

        await Assert.That(containment.IsInside(Folder, climbing)).IsFalse();
        await Assert.That(containment.IsAtOrInsideExactly(Folder, climbing)).IsFalse();
    }

    [Test]
    public async Task ADifferentlyCasedPath_IsInside_OnlyWhereTheOsIgnoresCase()
    {
        var path = _fileSystem.Path.Combine(Folder.ToUpperInvariant(), "abc");

        await Assert.That(Create(StringComparison.OrdinalIgnoreCase).IsInside(Folder, path)).IsTrue();
        await Assert.That(Create(StringComparison.Ordinal).IsInside(Folder, path)).IsFalse();
    }

    [Test]
    public async Task TheExactCheck_NeverIgnoresCase()
    {
        var path = _fileSystem.Path.Combine(Folder.ToUpperInvariant(), "abc");

        await Assert.That(Create(StringComparison.OrdinalIgnoreCase).IsAtOrInsideExactly(Folder, path)).IsFalse();
    }

    [Test]
    public async Task APathBelowARootFolder_IsInside()
    {
        var containment = Create(StringComparison.Ordinal);
        var root = _fileSystem.Path.GetPathRoot(Folder)!;

        await Assert.That(containment.IsInside(root, Folder)).IsTrue();
        await Assert.That(containment.IsAtOrInsideExactly(root, Folder)).IsTrue();
    }

    [Test]
    public async Task ARootFolderItself_IsNotInside_ButIsAtOrInside()
    {
        var containment = Create(StringComparison.Ordinal);
        var root = _fileSystem.Path.GetPathRoot(Folder)!;

        await Assert.That(containment.IsInside(root, root)).IsFalse();
        await Assert.That(containment.IsAtOrInsideExactly(root, root)).IsTrue();
    }

    [Test]
    public async Task TheSameFolder_WithOrWithoutATrailingSeparator_IsTheSame()
    {
        var containment = Create(StringComparison.Ordinal);

        await Assert.That(containment.IsSame(Folder, Folder + _fileSystem.Path.DirectorySeparatorChar)).IsTrue();
        await Assert.That(containment.IsSame(Folder, _fileSystem.Path.Combine(Folder, "abc"))).IsFalse();
    }

    [Test]
    [Arguments(StringComparison.Ordinal, false)]
    [Arguments(StringComparison.OrdinalIgnoreCase, true)]
    public async Task AnotherCase_IsTheSameOnlyWhereTheOsIgnoresCase(StringComparison osComparison, bool expected)
    {
        var containment = Create(osComparison);

        await Assert.That(containment.IsSame(Folder, Folder.ToUpperInvariant())).IsEqualTo(expected);
    }

    [Test]
    public async Task TheRootFolder_IsTheSameAsItself()
    {
        var root = _fileSystem.Path.GetPathRoot(Folder)!;

        await Assert.That(Create(StringComparison.Ordinal).IsSame(root, root)).IsTrue();
        await Assert.That(Create(StringComparison.Ordinal).IsSame(root, Folder)).IsFalse();
    }
}