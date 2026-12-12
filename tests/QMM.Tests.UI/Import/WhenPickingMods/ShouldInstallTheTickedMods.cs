using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.App.Dialogs.Models;
using QMM.App.Import.ViewModels;
using QMM.App.Import.Views;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Import.WhenPickingMods;

/// <summary>
/// Spec acceptance test 22: the selection list appears for a zip holding two mods.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldInstallTheTickedMods
{
    private readonly HeadlessSession _session;

    public ShouldInstallTheTickedMods(HeadlessSession session)
    {
        _session = session;
    }

    private static FoundModRoot Root(string name) =>
        new(name, $"Pack/{name}", new ManifestReadResult(ManifestStatus.Valid, new ModManifest(name, [], []), null));

    [Test]
    public async Task ListsBothMods_WithCheckboxes_AndReturnsTheTickedOnes()
    {
        var (title, labels, result) = await _session.Dispatch(async () =>
        {
            var host = DialogHost.Show(new ViewRegistration(typeof(ModRootPickerViewModel), () => new ModRootPickerView()));

            var picking = host.Dialogs.ShowDialogAsync(new ModRootPickerViewModel("Pack.zip", [Root("ModA"), Root("ModB")]));
            var dialog = host.ShownDialog();
            var first = host.Find<CheckBox>("ModRootPicker.Choice1");
            var second = host.Find<CheckBox>("ModRootPicker.Choice2");
            var labels = new[] { first, second }
                .Select(box => string.Join(" | ", box.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).Where(text => !string.IsNullOrEmpty(text))))
                .ToList();
            second.IsChecked = false;
            var install = host.Find<Button>("ModRootPicker.Install");
            install.Command!.Execute(install.CommandParameter);

            var picked = await picking;
            var dialogTitle = dialog.Title;
            host.Close();
            return (dialogTitle, labels, picked);
        });

        await Assert.That(title).IsEqualTo("Choose mods to install");
        await Assert.That(labels).IsEquivalentTo(["ModA | Pack/ModA", "ModB | Pack/ModB"]);
        await Assert.That(result!.Select(root => root.UniqueModName!)).IsEquivalentTo(["ModA"]);
    }
}