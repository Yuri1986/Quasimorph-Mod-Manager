using NSubstitute;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Services;
using QMM.App.Dialogs.ViewModels;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Dialogs.WhenShowingDialogFromAnyThread;

// The dispatcher records the hand-over without running it, so no window is created here.
public class ShouldGoThroughTheUiDispatcher
{
    private readonly RecordingUiDispatcher _dispatcher = new() { RunsInvokedWork = false };
    private readonly IViewFactory _views = Substitute.For<IViewFactory>();
    private readonly IWindowOwnerProvider _owners = Substitute.For<IWindowOwnerProvider>();
    private readonly AvaloniaDialogService _service;

    public ShouldGoThroughTheUiDispatcher()
    {
        _service = new AvaloniaDialogService(_views, _owners, _dispatcher);
    }

    [Test]
    public async Task ForAMessage()
    {
        await _service.ShowMessageAsync("Title", "Message");

        await AssertMarshalledOnce();
    }

    [Test]
    public async Task ForAChoice()
    {
        await _service.ChooseAsync(
            App.Dialogs.Models.DialogKind.Error,
            "Title",
            "Message",
            [new App.Dialogs.Models.DialogChoice<bool>("Open settings", true), new App.Dialogs.Models.DialogChoice<bool>("Close", false)]);

        await AssertMarshalledOnce();
    }

    [Test]
    public async Task ForAnErrorWithOnlyClose()
    {
        await _service.ShowErrorAsync("Title", "Message");

        await AssertMarshalledOnce();
    }

    [Test]
    public async Task ForAConfirmation()
    {
        await _service.ConfirmAsync("Title", "Message", "Yes", "No");

        await AssertMarshalledOnce();
    }

    [Test]
    public async Task ForAnyDialog()
    {
        await _service.ShowDialogAsync(new MessageDialogViewModel(App.Dialogs.Models.DialogKind.Information, "Title", "Message", ["OK"]));

        await AssertMarshalledOnce();
    }

    private async Task AssertMarshalledOnce()
    {
        await Assert.That(_dispatcher.Invocations).IsEqualTo(1);
        _views.DidNotReceiveWithAnyArgs().Create(default!);
        _owners.DidNotReceive().GetOwner();
    }
}