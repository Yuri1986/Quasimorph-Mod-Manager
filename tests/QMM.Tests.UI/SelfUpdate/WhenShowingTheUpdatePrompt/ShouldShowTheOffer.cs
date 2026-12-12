using Avalonia.Controls;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Dialogs.Models;
using QMM.App.SelfUpdate.ViewModels;
using QMM.App.SelfUpdate.Views;
using QMM.Core.Operations.Services;
using QMM.Core.SelfUpdate.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.SelfUpdate.WhenShowingTheUpdatePrompt;

/// <summary>
/// Spec "QMM self-update", Startup prompt: both versions, the release notes, "Update now" / "Later"; "Update now" is
/// disabled while another operation runs.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldShowTheOffer
{
    private static readonly SelfUpdateOffer Offer = new(
        "0.1.0",
        "0.1.1",
        "Fixed the queue.",
        new Uri("https://github.com/Yuri1986/Quasimorph-Mod-Manager/releases/tag/v0.1.1"),
        UpdatesInPlace: false);

    private readonly HeadlessSession _session;

    public ShouldShowTheOffer(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task WithVersionsNotesAndButtons_AndLaterCloses()
    {
        var seen = await _session.Dispatch(async () =>
        {
            var host = DialogHost.Show(new ViewRegistration(typeof(SelfUpdateDialogViewModel), () => new SelfUpdateDialogView()));
            var tracker = new OperationTracker();
            using var install = tracker.Begin("Installing 3 mods");
            using var prompt = new SelfUpdateDialogViewModel(
                Offer,
                (_, _) => Task.FromResult(SelfUpdateOutcome.ReleasePageOpened),
                tracker,
                new ImmediateUiDispatcher(),
                NullLogger<SelfUpdateDialogViewModel>.Instance);

            var showing = host.Dialogs.ShowDialogAsync(prompt);
            var dialog = host.ShownDialog();
            var title = dialog.Title;
            var heading = host.Find<TextBlock>("SelfUpdate.Heading").Text;
            var notes = host.Find<SelectableTextBlock>("SelfUpdate.ReleaseNotes").Text;
            var manualCopyShown = host.Find<TextBlock>("SelfUpdate.ManualCopy").IsVisible;
            var updateNowEnabled = host.Find<Button>("SelfUpdate.UpdateNow").IsEffectivelyEnabled;
            var cancelShown = host.Find<Button>("SelfUpdate.Cancel").IsVisible;
            var later = host.Find<Button>("SelfUpdate.Later");
            later.Command!.Execute(later.CommandParameter);
            var outcome = await showing;
            host.Close();
            return new Seen(title, heading, notes, manualCopyShown, updateNowEnabled, cancelShown, outcome);
        });

        await Assert.That(seen.Title).IsEqualTo("QMM update");
        await Assert.That(seen.Heading).IsEqualTo("QMM 0.1.1 is available (you have 0.1.0).");
        await Assert.That(seen.Notes).IsEqualTo("Fixed the queue.");
        await Assert.That(seen.ManualCopyShown).IsTrue();
        await Assert.That(seen.UpdateNowEnabled).IsFalse();
        await Assert.That(seen.CancelShown).IsFalse();
        await Assert.That(seen.Outcome).IsNull();
    }

    /// <summary>
    /// What the dialog showed, and what it closed with.
    /// </summary>
    private sealed record Seen(
        string? Title,
        string? Heading,
        string? Notes,
        bool ManualCopyShown,
        bool UpdateNowEnabled,
        bool CancelShown,
        SelfUpdateOutcome? Outcome);
}