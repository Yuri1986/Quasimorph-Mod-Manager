using NSubstitute;

using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library.WhenDecoratingRows;

/// <summary>
/// The row decorator's problems: checked again against the staged load order when it is known, otherwise the scan's
/// problems; a duplicate UniqueModName marks the row as a duplicate.
/// </summary>
public class ForProblems
{
    private readonly MainWindowViewModelBuilder _builder = new();
    private readonly LibraryFixture _fixture = new();

    private static ModRowViewModel Row(InstalledMod mod) =>
        new(mod, mod.Folder, "Source", Substitute.For<IModRowActions>());

    [Test]
    public async Task AMissingDependency_DependsOnTheStagedActiveList()
    {
        var mods = new[] { _fixture.Mod("Dep", "Dep"), _fixture.Mod("User", "User", dependencies: ["Dep"]) };
        var rows = mods.Select(Row).ToList();
        var staged = new ModLoadOrder(["Dep", "User"], ["Dep"]);
        var scanProblems = LibraryFixture.Snapshot(mods, new ModLoadOrder(["Dep", "User"], [])).Problems;

        _builder.BuildRowDecorator().Decorate(rows, new ModRowDecoration(staged, ["User"], mods, scanProblems, null));

        await Assert.That(rows[1].Problems).IsNotNull().Because("its dependency is staged as inactive");
        await Assert.That(scanProblems.Any(problem => problem.Folders.Contains("User"))).IsFalse();
    }

    [Test]
    public async Task WithoutAKnownLoadOrder_TheScansProblemsAreShown()
    {
        var mods = new[] { _fixture.Mod("A", "Same"), _fixture.Mod("B", "Same"), _fixture.Mod("C", "C") };
        var rows = mods.Select(Row).ToList();
        var scanProblems = LibraryFixture.Snapshot(mods).Problems;

        _builder.BuildRowDecorator().Decorate(rows, new ModRowDecoration(null, [], mods, scanProblems, null));

        await Assert.That(rows[0].IsDuplicate).IsTrue();
        await Assert.That(rows[1].IsDuplicate).IsTrue();
        await Assert.That(rows[0].Problems).IsNotNull();
        await Assert.That(rows[2].IsDuplicate).IsFalse();
        await Assert.That(rows[2].Problems).IsNull();
    }
}