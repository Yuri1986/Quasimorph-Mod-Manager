using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.Views;
using QMM.App.Import.ViewModels;
using QMM.App.Import.Views;
using QMM.App.Threading.Services;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Headless.Services;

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

    private static T Find<T>(Visual root, string automationId)
        where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    private static FoundModRoot Root(string name) =>
        new(name, $"Pack/{name}", new ManifestReadResult(ManifestStatus.Valid, new ModManifest(name, [], []), null));

    [Test]
    public async Task ListsBothMods_WithCheckboxes_AndReturnsTheTickedOnes()
    {
        var (title, labels, result) = await _session.Dispatch(async () =>
        {
            var owner = new Window();
            owner.Show();
            var views = new ViewFactory([new ViewRegistration(typeof(ModRootPickerViewModel), () => new ModRootPickerView())]);
            var service = new AvaloniaDialogService(views, new FixedOwner(owner), new AvaloniaUiDispatcher());

            var picking = service.ShowDialogAsync(new ModRootPickerViewModel("Pack.zip", [Root("ModA"), Root("ModB")]));
            Dispatcher.UIThread.RunJobs();
            var dialog = owner.OwnedWindows.OfType<DialogWindow>().Single();
            var first = Find<CheckBox>(dialog, "ModRootPicker.Choice1");
            var second = Find<CheckBox>(dialog, "ModRootPicker.Choice2");
            var labels = new[] { first, second }
                .Select(box => string.Join(" | ", box.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).Where(text => !string.IsNullOrEmpty(text))))
                .ToList();
            second.IsChecked = false;
            var install = Find<Button>(dialog, "ModRootPicker.Install");
            install.Command!.Execute(install.CommandParameter);

            var picked = await picking;
            var dialogTitle = dialog.Title;
            owner.Close();
            return (dialogTitle, labels, picked);
        });

        await Assert.That(title).IsEqualTo("Choose mods to install");
        await Assert.That(labels).IsEquivalentTo(["ModA | Pack/ModA", "ModB | Pack/ModB"]);
        await Assert.That(result!.Select(root => root.UniqueModName!)).IsEquivalentTo(["ModA"]);
    }

    private sealed class FixedOwner : IWindowOwnerProvider
    {
        private readonly Window _owner;

        public FixedOwner(Window owner)
        {
            _owner = owner;
        }

        public Window? GetOwner() => _owner;
    }
}