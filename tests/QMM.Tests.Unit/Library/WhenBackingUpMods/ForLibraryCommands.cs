namespace QMM.Tests.Unit.Library.WhenBackingUpMods;

/// <summary>
/// Spec "Mod backups": the details panel's Back up acts on the selection (like Remove), a row's context menu on that
/// row or on the selection it is part of, and More → Back up all mods on every installed mod.
/// </summary>
public class ForLibraryCommands : LibraryViewModelTestBase
{
    [Test]
    public async Task TheDetailsPanel_BacksUpTheSelectedModsOfTheList()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Active.SelectedRows.Add(Row(library, "MCM"));
        library.Active.SelectedRows.Add(Row(library, "blvcknwh1te_QM_MCM_IngameMenu"));
        library.SelectedMod = Row(library, "MCM");

        await library.Details.BackUpSelectedCommand.ExecuteAsync(null);

        await Assert.That(Builder.Backup.Requests.Single().Select(mod => mod.Folder))
            .IsEquivalentTo(["MCM", "blvcknwh1te_QM_MCM_IngameMenu"]);
    }

    [Test]
    public async Task TheDetailsPanel_WithoutASelection_IsDisabled()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(library.Details.BackUpSelectedCommand.CanExecute(null)).IsFalse();
    }

    [Test]
    public async Task ARowOfSeveralSelected_BacksUpTheWholeSelection()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Active.SelectedRows.Add(Row(library, "MCM"));
        library.Active.SelectedRows.Add(Row(library, "blvcknwh1te_QM_MCM_IngameMenu"));

        await Row(library, "MCM").BackUpCommand.ExecuteAsync(null);

        await Assert.That(Builder.Backup.Requests.Single().Select(mod => mod.Folder))
            .IsEquivalentTo(["MCM", "blvcknwh1te_QM_MCM_IngameMenu"]);
    }

    [Test]
    public async Task ARowOutsideTheSelection_BacksUpOnlyItself()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.Active.SelectedRows.Add(Row(library, "MCM"));
        library.Active.SelectedRows.Add(Row(library, "blvcknwh1te_QM_MCM_IngameMenu"));

        await Row(library, "ShowHunger").BackUpCommand.ExecuteAsync(null);

        await Assert.That(Builder.Backup.Requests.Single().Select(mod => mod.Folder)).IsEquivalentTo(["ShowHunger"]);
    }

    [Test]
    public async Task BackUpAllMods_BacksUpEveryInstalledMod()
    {
        var viewModel = Builder.UseLibrary(Fixture.ExistingInstall()).Build();
        await viewModel.Library.RefreshCommand.ExecuteAsync(null);

        await viewModel.TopBar.ModsMenu.BackUpAllCommand.ExecuteAsync(null);

        await Assert.That(Builder.Backup.Requests.Single().Select(mod => mod.Folder))
            .IsEquivalentTo(viewModel.Library.Mods.Select(row => row.Folder));
    }
}