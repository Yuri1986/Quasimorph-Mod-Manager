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

namespace QMM.Tests.UI.Dialogs.WhenShowingChoice;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldReturnTheClickedValue
{
    private readonly HeadlessSession _session;

    public ShouldReturnTheClickedValue(HeadlessSession session)
    {
        _session = session;
    }

    private static T Find<T>(Visual root, string automationId)
        where T : Control =>
        root.GetVisualDescendants().OfType<T>().Single(c => AutomationProperties.GetAutomationId(c) == automationId);

    /// <param name="automationId">The button to click, or <see langword="null" /> to close the window without one.</param>
    private Task<(int Value, IReadOnlyList<string> Texts)> Choose(string? automationId) =>
        _session.Dispatch(async () =>
        {
            var owner = new Window();
            owner.Show();
            var views = new ViewFactory([new ViewRegistration(typeof(MessageDialogViewModel), () => new MessageDialogView())]);
            var service = new AvaloniaDialogService(views, new FixedOwner(owner), new AvaloniaUiDispatcher());

            var choosing = service.ChooseAsync(
                DialogKind.Question,
                "Pick",
                "Pick one",
                [new DialogChoice<int>("One", 1), new DialogChoice<int>("Two", 2), new DialogChoice<int>("Cancel", 0)]);
            Dispatcher.UIThread.RunJobs();
            var dialog = owner.OwnedWindows.OfType<DialogWindow>().Single();
            IReadOnlyList<string> texts = [.. dialog.GetVisualDescendants().OfType<Button>().Select(b => b.Content?.ToString() ?? string.Empty)];
            if (automationId is null)
            {
                dialog.Close();
            }
            else
            {
                var button = Find<Button>(dialog, automationId);
                button.Command!.Execute(button.CommandParameter);
            }

            var value = await choosing;
            owner.Close();
            return (value, texts);
        });

    [Test]
    public async Task TheButtons_ShowTheChoicesTexts()
    {
        var (_, texts) = await Choose("Dialog.Button1");

        await Assert.That(texts).IsEquivalentTo(["One", "Two", "Cancel"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("Dialog.Button1", 1)]
    [Arguments("Dialog.Button2", 2)]
    [Arguments("Dialog.Button3", 0)]
    public async Task AClick_ReturnsItsChoicesValue(string automationId, int expected)
    {
        var (value, _) = await Choose(automationId);

        await Assert.That(value).IsEqualTo(expected);
    }

    [Test]
    public async Task ClosingWithoutAClick_ReturnsTheLastChoice()
    {
        var (value, _) = await Choose(null);

        await Assert.That(value).IsEqualTo(0);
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