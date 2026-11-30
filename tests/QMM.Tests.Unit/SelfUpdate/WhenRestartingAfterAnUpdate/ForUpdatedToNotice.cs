using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Dialogs.Models;
using QMM.App.SelfUpdate.Services;
using QMM.App.Startup.Models;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.SelfUpdate.WhenRestartingAfterAnUpdate;

public class ForUpdatedToNotice
{
    private readonly RecordingDialogService _dialogs = new();

    [Test]
    public async Task AfterAnUpdate_ItSaysUpdatedTo()
    {
        var options = StartupOptions.Default with { UpdatedToVersion = "0.1.1" };

        await new UpdatedToNotice(options, _dialogs, NullLogger<UpdatedToNotice>.Instance).ShowAsync();

        var shown = _dialogs.Shown.Single();
        await Assert.That(shown.Kind).IsEqualTo(DialogKind.Information);
        await Assert.That(shown.Title).IsEqualTo(UpdatedToNotice.Title);
        await Assert.That(shown.Message).IsEqualTo("Updated to 0.1.1.");
    }

    [Test]
    public async Task AnOrdinaryStart_ShowsNothing()
    {
        await new UpdatedToNotice(StartupOptions.Default, _dialogs, NullLogger<UpdatedToNotice>.Instance).ShowAsync();

        await Assert.That(_dialogs.Shown).IsEmpty();
    }
}