using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;

using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Dialogs.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Dialogs.WhenPressingEnter;

/// <summary>
/// Enter answers a choice dialog's default button, which also has the focus when it opens: the first unless the caller
/// names the last.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldClickTheDefaultButton
{
    private readonly HeadlessSession _session;

    public ShouldClickTheDefaultButton(HeadlessSession session)
    {
        _session = session;
    }

    private Task<(int Value, string? Focused)> PressEnter(DialogDefaultButton defaultButton) =>
        _session.Dispatch(async () =>
        {
            var host = DialogHost.Show(new ViewRegistration(typeof(MessageDialogViewModel), () => new MessageDialogView()));
            var choosing = host.Dialogs.ChooseAsync(
                DialogKind.Question,
                "Pick",
                "Pick one",
                [new DialogChoice<int>("One", 1), new DialogChoice<int>("Two", 2), new DialogChoice<int>("Cancel", 0)],
                defaultButton);
            var dialog = host.ShownDialog();
            var focused = (dialog.FocusManager?.GetFocusedElement() as Button)?.Content?.ToString();
            // Enter closes the dialog, so there's no window left to release the key on.
            dialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();

            var value = await choosing;
            host.Close();
            return (value, focused);
        });

    [Test]
    public async Task TheFirstByDefault()
    {
        var (value, focused) = await PressEnter(DialogDefaultButton.First);

        await Assert.That(value).IsEqualTo(1);
        await Assert.That(focused).IsEqualTo("One");
    }

    [Test]
    public async Task TheLastWhenTheCallerNamesIt()
    {
        var (value, focused) = await PressEnter(DialogDefaultButton.Last);

        await Assert.That(value).IsEqualTo(0);
        await Assert.That(focused).IsEqualTo("Cancel");
    }
}