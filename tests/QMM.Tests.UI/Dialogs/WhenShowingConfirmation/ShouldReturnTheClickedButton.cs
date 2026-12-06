using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;
using QMM.App.Threading.Services;
using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Dialogs.WhenShowingConfirmation;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldReturnTheClickedButton
{
    private readonly HeadlessSession _session;

    public ShouldReturnTheClickedButton(HeadlessSession session)
    {
        _session = session;
    }

    private static T Find<T>(Visual root, string automationId)
        where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    private Task<(string? Title, string? Message, bool Confirmed, bool Closed)> ClickButton(string automationId) =>
        _session.Dispatch(async () =>
        {
            var owner = new Window();
            owner.Show();
            var views = new ViewFactory([new ViewRegistration(typeof(MessageDialogViewModel), () => new MessageDialogView())]);
            var service = new AvaloniaDialogService(views, new FixedOwner(owner), new AvaloniaUiDispatcher());

            var confirmation = service.ConfirmAsync("Remove mod", "Remove SampleMod?", "Remove", "Cancel");
            Dispatcher.UIThread.RunJobs();
            var dialog = owner.OwnedWindows.OfType<DialogWindow>().Single();
            var title = dialog.Title;
            var message = Find<SelectableTextBlock>(dialog, "Dialog.Message").Text;
            var button = Find<Button>(dialog, automationId);
            button.Command!.Execute(button.CommandParameter);

            var confirmed = await confirmation;
            var closed = !dialog.IsVisible;
            owner.Close();
            return (title, message, confirmed, closed);
        });

    [Test]
    public async Task TrueForTheConfirmButton()
    {
        var (title, message, confirmed, closed) = await ClickButton("Dialog.Button1");

        await Assert.That(title).IsEqualTo("Remove mod");
        await Assert.That(message).IsEqualTo("Remove SampleMod?");
        await Assert.That(confirmed).IsTrue();
        await Assert.That(closed).IsTrue();
    }

    [Test]
    public async Task FalseForTheCancelButton()
    {
        var (_, _, confirmed, closed) = await ClickButton("Dialog.Button2");

        await Assert.That(confirmed).IsFalse();
        await Assert.That(closed).IsTrue();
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