using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.Views;
using QMM.App.SelfUpdate.ViewModels;
using QMM.App.SelfUpdate.Views;
using QMM.App.Threading.Services;
using QMM.Core.Operations.Services;
using QMM.Core.SelfUpdate.Models;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Threading.Services;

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

    private static T Find<T>(Visual root, string automationId)
        where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    [Test]
    public async Task WithVersionsNotesAndButtons_AndLaterCloses()
    {
        var seen = await _session.Dispatch(async () =>
        {
            var owner = new Window();
            owner.Show();
            var views = new ViewFactory([new ViewRegistration(typeof(SelfUpdateDialogViewModel), () => new SelfUpdateDialogView())]);
            var service = new AvaloniaDialogService(views, new FixedOwner(owner), new AvaloniaUiDispatcher());
            var tracker = new OperationTracker();
            using var install = tracker.Begin("Installing 3 mods");
            using var prompt = new SelfUpdateDialogViewModel(
                Offer,
                (_, _) => Task.FromResult(SelfUpdateOutcome.ReleasePageOpened),
                tracker,
                new ImmediateUiDispatcher(),
                NullLogger.Instance);

            var showing = service.ShowDialogAsync(prompt);
            Dispatcher.UIThread.RunJobs();
            var dialog = owner.OwnedWindows.OfType<DialogWindow>().Single();
            var title = dialog.Title;
            var heading = Find<TextBlock>(dialog, "SelfUpdate.Heading").Text;
            var notes = Find<SelectableTextBlock>(dialog, "SelfUpdate.ReleaseNotes").Text;
            var manualCopyShown = Find<TextBlock>(dialog, "SelfUpdate.ManualCopy").IsVisible;
            var updateNowEnabled = Find<Button>(dialog, "SelfUpdate.UpdateNow").IsEffectivelyEnabled;
            var cancelShown = Find<Button>(dialog, "SelfUpdate.Cancel").IsVisible;
            var later = Find<Button>(dialog, "SelfUpdate.Later");
            later.Command!.Execute(later.CommandParameter);
            var outcome = await showing;
            owner.Close();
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