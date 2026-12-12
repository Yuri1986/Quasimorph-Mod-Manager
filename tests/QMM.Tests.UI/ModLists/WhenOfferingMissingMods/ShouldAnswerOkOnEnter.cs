using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;

using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;
using QMM.App.ModLists.Models;
using QMM.App.ModLists.Services;
using QMM.Core.GitHub.Services;
using QMM.Core.Library.Services;
using QMM.Core.ModLists.Models;
using QMM.Core.ModLists.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Queue.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.ModLists.WhenOfferingMissingMods;

/// <summary>
/// Spec "Mod lists", Missing mods: when QMM can download none of the missing mods, the notice's default is OK, so Enter
/// keeps the entries instead of removing them.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldAnswerOkOnEnter
{
    private readonly HeadlessSession _session;

    public ShouldAnswerOkOnEnter(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task WhenNothingCanBeDownloaded_AndRemoveNothing()
    {
        var queue = new ScriptedAddToQueueWorkflow();
        var answer = await _session.Dispatch(async () =>
        {
            var host = DialogHost.Show(new ViewRegistration(typeof(MessageDialogViewModel), () => new MessageDialogView()));
            var offer = new MissingModsOffer(
                new ModListComposer(),
                host.Dialogs,
                new ShortListFormatter(),
                new GitHubUrls(),
                queue,
                new ModPageLinks(new WorkshopAddresses(), new GitHubUrls()));

            var offering = offer.OfferAsync(new ModList("Hand", [new ModListEntry("Manual", "By hand")]), []);
            var dialog = host.ShownDialog();
            // Enter closes the dialog, so there's no window left to release the key on.
            dialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();

            var result = await offering;
            host.Close();
            return result;
        });

        await Assert.That(answer.Choice).IsEqualTo(MissingModsChoice.Keep);
        await Assert.That(queue.AddCalls).IsEqualTo(0);
    }
}