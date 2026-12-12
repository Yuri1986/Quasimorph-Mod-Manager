using QMM.App.Dialogs.Models;
using QMM.Core.GitHub.Services;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Core.Storage.Services;

namespace QMM.Tests.Unit.ModLists.WhenUsingModListMenu;

/// <summary>
/// Spec "Mod lists": Export writes the Active list as the current list with download sources; Import adds a shared
/// list under a free name and loads it.
/// </summary>
public class ForImportAndExport : ModListMenuTestBase
{
    private string PathFor(string name)
    {
        var folder = Builder.FileSystem.Path.Combine(Builder.FileSystem.Path.GetTempPath(), "qmm-export");
        Builder.FileSystem.Directory.CreateDirectory(folder);
        return Builder.FileSystem.Path.Combine(folder, name);
    }

    [Test]
    public async Task Export_WritesTheActiveListWithSources()
    {
        var menu = await Menu(List("My: list", SavedActive));
        var path = PathFor("out.json");
        Builder.FilePicker.Answer(path);

        await menu.ExportCommand.ExecuteAsync(null);

        await Assert.That(Builder.FilePicker.SuggestedNames.Single()).IsEqualTo("My_ list.json");
        var exported = await new ModListFiles(Builder.FileSystem, new AtomicFileWriter(Builder.FileSystem), new GitHubUrls()).ImportAsync(path);
        await Assert.That(exported.Name).IsEqualTo("My: list");
        await Assert.That(exported.Mods.Select(entry => entry.UniqueModName)).IsEquivalentTo(SavedActive, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(exported.Mods[0].WorkshopId).IsEqualTo(3348894966UL);
    }

    [Test]
    public async Task Import_AddsTheListUnderAFreeName_AndLoadsIt()
    {
        var menu = await Menu(List("Default", SavedActive));
        var path = PathFor("shared.json");
        await new ModListFiles(Builder.FileSystem, new AtomicFileWriter(Builder.FileSystem), new GitHubUrls()).ExportAsync(path, List("Default", "ShowHunger"));
        Builder.FilePicker.Answer(path);

        await menu.ImportCommand.ExecuteAsync(null);

        await Assert.That(menu.Lists.Select(item => item.Name)).IsEquivalentTo(["Default", "Default (2)"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(menu.CurrentName).IsEqualTo("Default (2)");
        await Assert.That(Library.ActiveNames).IsEquivalentTo(["ShowHunger"]);
    }

    [Test]
    public async Task ABadFile_ShowsWhy()
    {
        var menu = await Menu(List("Default", SavedActive));
        var path = PathFor("bad.json");
        await Builder.FileSystem.File.WriteAllTextAsync(path, "{}");
        Builder.FilePicker.Answer(path);

        await menu.ImportCommand.ExecuteAsync(null);

        var dialog = Builder.Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Message).Contains("isn't a QMM mod list");
        await Assert.That(menu.Lists.Count).IsEqualTo(1);
    }

    [Test]
    public async Task CancelledPickers_DoNothing()
    {
        var menu = await Menu(List("Default", SavedActive));

        await menu.ImportCommand.ExecuteAsync(null);
        await menu.ExportCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
        await Assert.That(Builder.ModLists.SaveCount).IsEqualTo(0);
    }
}