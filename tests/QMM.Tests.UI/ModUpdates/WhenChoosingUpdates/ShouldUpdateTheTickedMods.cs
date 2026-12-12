using Avalonia.Controls;

using QMM.App.Dialogs.Models;
using QMM.App.Library.Services;
using QMM.App.ModUpdates.ViewModels;
using QMM.App.ModUpdates.Views;
using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.UI.Support.Services;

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

    private static ModUpdateItemViewModel Item(ulong id, int index) => new(
        new ModUpdateCandidate(
            new LibraryFixture().Mod($"{id} Mod", $"Mod{id}", new WorkshopModSource(id)),
            $"Mod {id}",
            new RemoteModVersion(RemoteModVersionKind.Available, DateTimeOffset.UnixEpoch, ChangeNotesUrl: new Uri("https://steamcommunity.com/"))),
        $"Workshop {id}",
        new LocalTimeFormatter(TimeProvider.System),
        index,
        _ => Task.CompletedTask);

    [Test]
    public async Task ListsTheModsTicked_AndReturnsTheTickedOnes()
    {
        var (title, ticked, result) = await _session.Dispatch(async () =>
        {
            var host = DialogHost.Show(new ViewRegistration(typeof(ModUpdatesDialogViewModel), () => new ModUpdatesDialogView()));

            var choosing = host.Dialogs.ShowDialogAsync(new ModUpdatesDialogViewModel([Item(1000001, 0), Item(1000002, 1)]));
            var dialog = host.ShownDialog();
            var first = host.Find<CheckBox>("ModUpdates.Item1");
            var second = host.Find<CheckBox>("ModUpdates.Item2");
            var wasTicked = first.IsChecked == true && second.IsChecked == true;
            _ = host.Find<Button>("ModUpdates.Item1.ChangeNotes");
            second.IsChecked = false;
            var update = host.Find<Button>("ModUpdates.UpdateSelected");
            update.Command!.Execute(update.CommandParameter);

            var chosen = await choosing;
            var dialogTitle = dialog.Title;
            host.Close();
            return (dialogTitle, wasTicked, chosen);
        });

        await Assert.That(title).IsEqualTo("Mod updates");
        await Assert.That(ticked).IsTrue();
        await Assert.That(result!.Select(update => update.Title)).IsEquivalentTo(["Mod 1000001"]);
    }
}