using Avalonia.Controls;

using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;
using QMM.App.ModLists.Models;
using QMM.App.ModLists.Services;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Library.Services;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.ModLists.WhenOfferingMissingMods;

/// <summary>
/// Spec "Mod lists", Missing mods: the offer shown in the real dialog has "Remove from list" between "Queue for
/// download" and "Not now", and clicking it answers the remove choice without queueing anything.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldOfferRemoveFromList
{
    private readonly HeadlessSession _session;

    public ShouldOfferRemoveFromList(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task AndAnswerItWhenClicked()
    {
        var queue = new ScriptedAddToQueueWorkflow();
        var (text, answer) = await _session.Dispatch(async () =>
        {
            var host = DialogHost.Show(new ViewRegistration(typeof(MessageDialogViewModel), () => new MessageDialogView()));
            var offer = new MissingModsOffer(
                new ModListComposer(),
                host.Dialogs,
                new ShortListFormatter(),
                new ModInputClassifier(new WorkshopUrls(new QueryStringReader()), new GitHubUrls()),
                queue,
                new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()));

            var offering = offer.OfferAsync(new ModList("Shared", [new ModListEntry("Gone", "Gone mod", WorkshopId: 123)]), []);
            host.ShownDialog();
            var button = host.Find<Button>("Dialog.Button2");
            var content = button.Content?.ToString();
            button.Command!.Execute(button.CommandParameter);

            var result = await offering;
            host.Close();
            return (content, result);
        });

        await Assert.That(text).IsEqualTo("Remove from list");
        await Assert.That(answer.Choice).IsEqualTo(MissingModsChoice.RemoveFromList);
        await Assert.That(answer.Missing.Single().UniqueModName).IsEqualTo("Gone");
        await Assert.That(queue.AddCalls).IsEqualTo(0);
    }
}