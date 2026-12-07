using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.Views;
using QMM.App.Queue.ViewModels;
using QMM.App.Queue.Views;
using QMM.App.Threading.Services;
using QMM.Core.GitHub.Services;
using QMM.Core.Http.Services;
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Queue.WhenAddingById;

/// <summary>
/// Spec "Adding mods", by link or ID: one box for several lines, each previewed as it was read.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldPreviewEveryLine
{
    private readonly HeadlessSession _session;

    public ShouldPreviewEveryLine(HeadlessSession session)
    {
        _session = session;
    }

    private static T Find<T>(Visual root, string automationId)
        where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    [Test]
    public async Task AndReturnTheTypedLines()
    {
        var (title, rejections, result) = await _session.Dispatch(async () =>
        {
            var owner = new Window();
            owner.Show();
            var views = new ViewFactory([new ViewRegistration(typeof(AddByIdViewModel), () => new AddByIdView())]);
            var service = new AvaloniaDialogService(views, new FixedOwner(owner), new AvaloniaUiDispatcher());

            var adding = service.ShowDialogAsync(new AddByIdViewModel(new ModInputClassifier(new WorkshopUrls(new QueryStringReader()), new GitHubUrls())));
            Dispatcher.UIThread.RunJobs();
            var dialog = owner.OwnedWindows.OfType<DialogWindow>().Single();
            var add = Find<Button>(dialog, "AddById.Add");
            var enabledBefore = add.IsEffectivelyEnabled;
            Find<TextBox>(dialog, "AddById.Input").Text = "3348894966\nnot an id";
            Dispatcher.UIThread.RunJobs();
            var lines = Find<ItemsControl>(dialog, "AddById.Preview").GetVisualDescendants().OfType<TextBlock>()
                .Select(text => text.Text ?? string.Empty)
                .ToList();
            if (enabledBefore || !add.IsEffectivelyEnabled)
            {
                throw new InvalidOperationException("Add should be enabled only once a line can be added.");
            }

            add.Command!.Execute(add.CommandParameter);
            var typed = await adding;
            var dialogTitle = dialog.Title;
            owner.Close();
            return (dialogTitle, lines, typed);
        });

        await Assert.That(title).IsEqualTo("Add by link or ID");
        await Assert.That(rejections).IsEquivalentTo(
            ["Workshop 3348894966", AddByIdViewModel.WorkshopNote, "not an id", $"Skipped: {ModInputClassifier.UnknownReason}"]);
        await Assert.That(result!.Select(input => input.Kind)).IsEquivalentTo([ModInputKind.Workshop, ModInputKind.Rejected]);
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