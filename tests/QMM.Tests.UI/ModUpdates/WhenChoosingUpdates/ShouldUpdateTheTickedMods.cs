using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.Views;
using QMM.App.Library.Services;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.ModUpdates.Views;
using QMM.App.Threading.Services;
using QMM.Core.Library.Models;
using QMM.Core.Library.Services;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.UI.ModUpdates.WhenChoosingUpdates;

/// <summary>
/// Spec acceptance test 16 (the dialog part): every outdated mod is listed ticked, and "Update selected" returns the
/// ticked ones.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldUpdateTheTickedMods
{
    private readonly HeadlessSession _session;

    public ShouldUpdateTheTickedMods(HeadlessSession session)
    {
        _session = session;
    }

    private static T Find<T>(Visual root, string automationId)
        where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    private static ModUpdateItemViewModel Item(ulong id, int index) => new(
        new ModUpdateCandidate(
            new LibraryFixture().Mod($"{id} Mod", $"Mod{id}", new WorkshopModSource(id)),
            $"Mod {id}",
            new RemoteModVersion(RemoteModVersionKind.Available, DateTimeOffset.UnixEpoch, ChangeNotesUrl: new Uri("https://steamcommunity.com/"))),
        $"Workshop {id}",
        new ModDisplayFormatter(new ModSourceDetector(), TimeProvider.System),
        index,
        _ => Task.CompletedTask);

    [Test]
    public async Task ListsTheModsTicked_AndReturnsTheTickedOnes()
    {
        var (title, ticked, result) = await _session.Dispatch(async () =>
        {
            var owner = new Window();
            owner.Show();
            var views = new ViewFactory([new ViewRegistration(typeof(ModUpdatesDialogViewModel), () => new ModUpdatesDialogView())]);
            var service = new AvaloniaDialogService(views, new FixedOwner(owner), new AvaloniaUiDispatcher());

            var choosing = service.ShowDialogAsync(new ModUpdatesDialogViewModel([Item(1000001, 0), Item(1000002, 1)]));
            Dispatcher.UIThread.RunJobs();
            var dialog = owner.OwnedWindows.OfType<DialogWindow>().Single();
            var first = Find<CheckBox>(dialog, "ModUpdates.Item1");
            var second = Find<CheckBox>(dialog, "ModUpdates.Item2");
            var wasTicked = first.IsChecked == true && second.IsChecked == true;
            _ = Find<Button>(dialog, "ModUpdates.Item1.ChangeNotes");
            second.IsChecked = false;
            var update = Find<Button>(dialog, "ModUpdates.UpdateSelected");
            update.Command!.Execute(update.CommandParameter);

            var chosen = await choosing;
            var dialogTitle = dialog.Title;
            owner.Close();
            return (dialogTitle, wasTicked, chosen);
        });

        await Assert.That(title).IsEqualTo("Mod updates");
        await Assert.That(ticked).IsTrue();
        await Assert.That(result!.Select(update => update.Title)).IsEquivalentTo(["Mod 1000001"]);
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