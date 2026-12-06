using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Dialogs.WhenSizingTheDialogWindow;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public sealed class ForAMessage
{
    private readonly HeadlessSession _session;

    public ForAMessage(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task WrapsALongMessageAt640PixelsWithTheButtonsInside()
    {
        var message = string.Join(' ', Enumerable.Repeat("The mods folder doesn't exist.", 40));
        var viewModel = new MessageDialogViewModel(DialogKind.Error, "Can't install", message, ["Open settings", "Close"]);

        var (width, inside) = await _session.Dispatch(() =>
        {
            var window = new DialogWindow { Content = new MessageDialogView { DataContext = viewModel } };
            window.Show();
            window.UpdateLayout();
            var result = (window.ClientSize.Width, new DialogLayout(window).AreInside("Dialog.Button1", "Dialog.Button2"));
            window.Close();
            return result;
        });

        await Assert.That(width).IsBetween(560, 640);
        await Assert.That(inside).IsTrue();
    }
}