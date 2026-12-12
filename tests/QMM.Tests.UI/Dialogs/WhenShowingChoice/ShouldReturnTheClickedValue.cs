using Avalonia.Controls;
using Avalonia.VisualTree;

using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Dialogs.WhenShowingChoice;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldReturnTheClickedValue
{
    private readonly HeadlessSession _session;

    public ShouldReturnTheClickedValue(HeadlessSession session)
    {
        _session = session;
    }

    /// <param name="automationId">The button to click, or <see langword="null" /> to close the window without one.</param>
    private Task<(int Value, IReadOnlyList<string> Texts)> Choose(string? automationId) =>
        Choose(automationId, [new DialogChoice<int>("One", 1), new DialogChoice<int>("Two", 2), new DialogChoice<int>("Cancel", 0)]);

    private Task<(int Value, IReadOnlyList<string> Texts)> Choose(string? automationId, IReadOnlyList<DialogChoice<int>> choices) =>
        _session.Dispatch(async () =>
        {
            var host = DialogHost.Show(new ViewRegistration(typeof(MessageDialogViewModel), () => new MessageDialogView()));

            var choosing = host.Dialogs.ChooseAsync(
                DialogKind.Question,
                "Pick",
                "Pick one",
                choices);
            var dialog = host.ShownDialog();
            IReadOnlyList<string> texts = [.. dialog.GetVisualDescendants().OfType<Button>().Select(b => b.Content?.ToString() ?? string.Empty)];
            if (automationId is null)
            {
                dialog.Close();
            }
            else
            {
                var button = host.Find<Button>(automationId);
                button.Command!.Execute(button.CommandParameter);
            }

            var value = await choosing;
            host.Close();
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
    public async Task AClickOnOneOfTwoButtonsWithTheSameText_ReturnsThatButtonsValue()
    {
        var (value, _) = await Choose(
            "Dialog.Button2",
            [new DialogChoice<int>("Same", 1), new DialogChoice<int>("Same", 2), new DialogChoice<int>("Cancel", 0)]);

        await Assert.That(value).IsEqualTo(2);
    }

    [Test]
    public async Task ClosingWithoutAClick_ReturnsTheLastChoice()
    {
        var (value, _) = await Choose(null);

        await Assert.That(value).IsEqualTo(0);
    }
}