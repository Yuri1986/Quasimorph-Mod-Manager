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
using QMM.Core.Queue.Models;
using QMM.Core.Queue.Services;
using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Queue.WhenAddingById;

/// <summary>
/// Spec "Adding mods", by ID or URL: one box for several lines; lines that can't be added are listed with a reason.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldPreviewEveryLine(HeadlessSession session)
{
    private static T Find<T>(Visual root, string automationId)
        where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    [Test]
    public async Task AndReturnTheTypedLines()
    {
        var (title, rejections, result) = await session.Dispatch(async () =>
        {
            var owner = new Window();
            owner.Show();
            var views = new ViewFactory([new ViewRegistration(typeof(AddByIdViewModel), () => new AddByIdView())]);
            var service = new AvaloniaDialogService(views, new FixedOwner(owner));

            var adding = service.ShowDialogAsync(new AddByIdViewModel(new ModInputClassifier()));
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

    private sealed class FixedOwner(Window owner) : IWindowOwnerProvider
    {
        public Window? GetOwner() => owner;
    }
}