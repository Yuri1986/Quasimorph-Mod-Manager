using Avalonia.Controls;

using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Dialogs.WhenShowingConfirmation;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldReturnTheClickedButton
{
    private readonly HeadlessSession _session;

    public ShouldReturnTheClickedButton(HeadlessSession session)
    {
        _session = session;
    }

    private Task<(string? Title, string? Message, bool Confirmed, bool Closed)> ClickButton(string automationId) =>
        _session.Dispatch(async () =>
        {
            var host = DialogHost.Show(new ViewRegistration(typeof(MessageDialogViewModel), () => new MessageDialogView()));

            var confirmation = host.Dialogs.ConfirmAsync("Remove mod", "Remove SampleMod?", "Remove", "Cancel");
            var dialog = host.ShownDialog();
            var title = dialog.Title;
            var message = host.Find<SelectableTextBlock>("Dialog.Message").Text;
            var button = host.Find<Button>(automationId);
            button.Command!.Execute(button.CommandParameter);

            var confirmed = await confirmation;
            var closed = !dialog.IsVisible;
            host.Close();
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
}